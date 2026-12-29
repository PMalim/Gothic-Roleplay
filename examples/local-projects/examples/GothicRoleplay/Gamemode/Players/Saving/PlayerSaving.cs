using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Saving players: every minute, on leaving and when the gamemode stops.</summary>
public sealed partial class Gamemode
{
    private static readonly TimeSpan SavePeriod = TimeSpan.FromSeconds(60);
    private TimeSpan nextSave;

    private void SavePlayers(TimeSpan now)
    {
        if (now < nextSave)
        {
            return;
        }

        nextSave = now + SavePeriod;
        RetryGraves();
        SaveSoils();
        foreach (Player player in server.Players)
        {
            if (!characters.TryGetValue(player.Id, out PlayerCharacter? character))
            {
                continue;
            }

            if (character.IsLoaded)
            {
                SavePlayer(player, character);
            }
            else if (!character.IsLoading)
            {
                LoadPlayer(player, character);
            }
        }
    }

    private void LeavePlayer(Player player)
    {
        if (characters.Remove(player.Id, out PlayerCharacter? character))
        {
            SavePlayer(player, character);
            if (store is not null && character.IsLoaded)
            {
                // The database keeps the guild by identity; another player with this nickname must not inherit it.
                director.Guilds.Remove(character.Nickname);
            }
        }
    }

    private void SavePlayer(Player player, PlayerCharacter character)
    {
        if (store is null || !character.IsLoaded)
        {
            return;
        }

        character.CountTime(server.Clock.Elapsed);
        try
        {
            PlayerRecord record = Describe(player, character);
            store.Save(record with { Diary = character.Diary.Take() });
        }
        catch (Exception error) when (error is GothicApiException or ObjectDisposedException)
        {
            server.Log($"Database: the state of the player {character.Nickname} was not read: {error.Message}");
        }
    }

    private PlayerRecord Describe(Player player, PlayerCharacter character)
    {
        Position position = player.Position;
        return character.Fill(new PlayerRecord
        {
            Key = character.Key,
            Nickname = character.Nickname,
            Guild = director.GuildOf(character.Nickname),
            World = player.World.Value,
            X = position.X,
            Y = position.Y,
            Z = position.Z,
            Angle = player.Angle.Degrees,
            Health = character.IsUnconscious || player.IsDead ? 0 : player.Health,
            Stamina = (float?)character.Stamina?.Value,
            Inventory = InventoryOf(player, character),
            GrudgeHours = director.GrudgesOf(character.Nickname),
        });
    }

    private void StopPlayers()
    {
        SaveSoils();
        foreach (Player player in server.Players)
        {
            LeavePlayer(player);
        }

        if (store is not null && !store.Finish(TimeSpan.FromSeconds(8)))
        {
            server.Log("Database: some of the saves did not finish before the stop.");
        }
    }
}
