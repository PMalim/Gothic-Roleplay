using System.Diagnostics.CodeAnalysis;
using GothicRoleplay.Persistence;
using GothicRoleplay.Players;
using GothicRoleplay.Players.Diary;

namespace GothicRoleplay;

/// <summary>
/// Players as a part of the world: loading on entry, saving every minute and on leaving, names given to others.
/// </summary>
public sealed partial class Gamemode
{
    private readonly Dictionary<PlayerId, PlayerCharacter> characters = [];
    private PlayerStore? store;

    private void StartPlayers()
    {
        director.RelationsOf = name => FindCharacter(name)?.Relations;
        server.Network.On<PersonMemoryMessage>(RememberPerson, PersonLimits);
        server.Events.Tick.Subscribe(e => SavePlayers(e.Elapsed));
        StartDiaries();
        // Early, while the player can still be read.
        server.Events.PlayerDisconnected.Subscribe(e => LeavePlayer(e.Player), priority: 100);

        string? connection = DatabaseSettings.ConnectionString();
        if (connection is null)
        {
            server.Log($"Database: {DatabaseSettings.DefaultFile} is missing, so players and relations are lost when they leave. Run database/start-database.ps1.");
            return;
        }

        store = new PlayerStore(new PlayerRepository(connection), message => server.Post(s => s.Log(message)));
        server.Run(PrepareDatabase);
    }

    private async Task PrepareDatabase()
    {
        try
        {
            IReadOnlyList<string> applied = await store!.Prepare();
            string changes = applied.Count > 0 ? $", migrations: {string.Join(", ", applied)}" : "";
            server.Log($"Database: PostgreSQL is ready{changes}.");
            await LoadGraves();
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            server.Log($"Database: no connection ({error.Message}). The gamemode works, and players are loaded once the database is back.");
        }
    }

    /// <summary>After a reload of the gamemode: whoever was in the world plays on, the rest sign in again.</summary>
    private void Return(Player player)
    {
        if (store is null)
        {
            string guest = KeyFor(player);
            characters[player.Id] = new PlayerCharacter(guest, player.Name) { CountedAt = server.Clock.Elapsed, KeepsBody = true };
            Introduce(player, guest);
            return;
        }

        if (player.VirtualWorld.Value != 0)
        {
            EnterLobby(player, "");
            return;
        }

        server.Run(async () =>
        {
            string? key = null;
            try
            {
                key = await store.Ask(accounts => accounts.KeyOfAsync(player.Name));
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                server.Log($"Database: the player was not recognised after the reload: {error.Message}");
            }

            if (!player.IsValid)
            {
                return;
            }

            if (key is null)
            {
                player.Kick(Tr("The gamemode has changed. Join again."));
                return;
            }

            var character = new PlayerCharacter(key, player.Name) { CountedAt = server.Clock.Elapsed, KeepsBody = true, Diary = new PlayerDiary(causes) };
            characters[player.Id] = character;
            Introduce(player, key);
            LoadPlayer(player, character);
        });
    }

    private void LoadPlayer(Player player, PlayerCharacter character)
    {
        if (store is null)
        {
            return;
        }

        character.IsLoading = true;
        server.Run(async () =>
        {
            try
            {
                PlayerRecord? record = await store.Load(character.Key);
                if (IsCurrent(player, character))
                {
                    Restore(player, character, record);
                }
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                server.Log($"Database: the player {character.Nickname} was not loaded: {error.Message}");
            }
            finally
            {
                character.IsLoading = false;
            }
        });
    }

    private bool IsCurrent(Player player, PlayerCharacter character) =>
        player.IsValid && characters.GetValueOrDefault(player.Id) == character;

    private void Restore(Player player, PlayerCharacter character, PlayerRecord? record)
    {
        character.Restore(record);
        if (record is not null)
        {
            if (record.Guild.Length > 0)
            {
                director.Guilds[character.Nickname] = record.Guild;
            }

            director.RestoreGrudges(character.Nickname, record.GrudgeHours);
            ApplyAttributes(player);
            RestoreBody(player, character, record);
            if (character.KeepsBody)
            {
                Recognize(player, character, record);
                OpenDiary(player, character);
            }
        }

        foreach (Player other in server.Players)
        {
            if (other.Id != player.Id && identityKeys.ContainsKey(other.Id))
            {
                SendMemory(player, other.Id);
            }
        }
    }

    /// <summary>The player still has the body and the items; only the knowledge whose they are was missing.</summary>
    private void Recognize(Player player, PlayerCharacter character, PlayerRecord record)
    {
        character.AccountId = record.AccountId;
        character.Look = record.Look;
        if (record.Inventory is not { } inventory)
        {
            return;
        }

        var ledger = new ItemLedger();
        foreach ((string item, int amount) in inventory.Items)
        {
            ledger.Add(item, amount);
        }

        ledgers[player.Id] = ledger;
        untracked.Remove(player.Id);
    }

    private void RestoreBody(Player player, PlayerCharacter character, PlayerRecord record)
    {
        if (character.KeepsBody || !player.IsSpawned || record.IsUntouched)
        {
            return;
        }

        Position place = player.Position;
        if (record.World.Equals(director.Content.Settings.World, StringComparison.OrdinalIgnoreCase))
        {
            place = new Position(record.X, record.Y, record.Z);
            player.Position = place;
            player.SetAngle(new Angle(record.Angle), false);
        }

        if (record.Health > 0)
        {
            player.Health = Math.Min(record.Health, player.MaxHealth);
            return;
        }

        // The client first has to build the body and put the gear on.
        character.IsUnconscious = true;
        server.Timers.After(GearSettles, () => LieDownAgain(player, character, place));
    }

    private PlayerCharacter? FindCharacter(string nickname) =>
        characters.Values.FirstOrDefault(character => character.Nickname.Equals(nickname, StringComparison.OrdinalIgnoreCase));

    private bool TryCharacter(Player player, [NotNullWhen(true)] out PlayerCharacter? character) =>
        characters.TryGetValue(player.Id, out character);
}
