using GothicRoleplay.Panel.Http;
using GothicRoleplay.Panel.Players;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Panel: changes of a character. Somebody in the world sees them at once, the others find them on entry.</summary>
public sealed partial class Gamemode
{
    /// <summary>Characters being changed in the database; nobody enters the world with them meanwhile.</summary>
    private readonly HashSet<string> editedKeys = [];

    private PlayerChanges Changes => new(director.Content, key => AgentWith(key) is { } agent ? director.IdentityOf(agent) : null, TitleOf);

    private async Task<string> ActOnPlayer(PanelRequest request)
    {
        string key = request.Text("key");
        string? done = await game.Ask(() =>
        {
            Player? player = key.Length > 0 ? PlayerWithKey(key) : PlayerWith(request.Number("id"));
            if (player is null)
            {
                return null;
            }

            string text = ActInWorld(player, request) ?? EditInWorld(player, request);
            Report(request, $"{player.Name}: {text}");
            return text;
        });
        return done ?? await EditAway(key, request);
    }

    private string EditInWorld(Player player, PanelRequest request)
    {
        if (!TryCharacter(player, out PlayerCharacter? character))
        {
            throw new PanelException(Tr("This player is still choosing a character."));
        }

        if (store is not null && !character.IsLoaded)
        {
            throw new PanelException(Tr("The database has not loaded this character yet."));
        }

        EditedPlayer edited = Edited(player, character);
        string guild = edited.Guild;
        Dictionary<string, int> before = edited.Items.Items.ToDictionary(item => item, edited.Items.AmountOf, StringComparer.OrdinalIgnoreCase);
        using var _ = causes.Begin("panel");
        string done = Changes.Apply(edited, request);
        if (edited.Guild != guild)
        {
            director.Guilds[player.Name] = edited.Guild;
        }

        if (request.Text("act") == "forgive")
        {
            Forgive(player);
        }

        ShowItems(player, before, edited.Items);
        ApplyAttributes(player);
        MissionsChanged(player, character);
        SendRelations(player);
        return done;
    }

    /// <summary>The ledger has already changed; the body gets the difference.</summary>
    private static void ShowItems(Player player, Dictionary<string, int> before, ItemLedger now)
    {
        foreach (string item in before.Keys.Union(now.Items, StringComparer.OrdinalIgnoreCase).ToArray())
        {
            int change = now.AmountOf(item) - before.GetValueOrDefault(item);
            if (change > 0)
            {
                player.Inventory.Give(new ItemInstance(item), change);
            }
            else if (change < 0)
            {
                player.Inventory.Remove(new ItemInstance(item), -change);
            }
        }
    }

    private async Task<string> EditAway(string key, PanelRequest request)
    {
        await game.Do(() => LockAway(key));
        try
        {
            PlayerRecord record = await LoadAway(key);
            (PlayerRecord changed, string done) = await game.Ask(() => Edit(record, request));
            if (!await store!.SaveNow(changed))
            {
                throw new PanelException(Tr("The database did not save the change."));
            }

            await game.Do(() => Report(request, $"{record.Nickname}: {done}"));
            return done;
        }
        finally
        {
            await game.Do(() => editedKeys.Remove(key));
        }
    }

    /// <summary>Whoever is just entering already holds the old state and would write it back.</summary>
    private void LockAway(string key)
    {
        bool isEntering = PlayerWithKey(key) is not null
            || lobby.Values.Any(session => session.Entering == key || session.Prologue?.Owned.Key == key);
        if (isEntering || !editedKeys.Add(key))
        {
            throw new PanelException(Tr("The player is just entering the game with this character. Try again in a moment."));
        }
    }

    private (PlayerRecord Changed, string Done) Edit(PlayerRecord record, PanelRequest request)
    {
        using var _ = causes.Begin("panel");
        if (request.Text("act") == "teleport")
        {
            Position place = PlaceIn(request);
            PlayerRecord moved = record with { World = director.Content.Settings.World, X = place.X, Y = place.Y, Z = place.Z, IsAway = true };
            return (moved, TextOfMove(place));
        }

        if (request.Text("act") is "kick" or "message" or "heal" or "kill")
        {
            throw new PanelException(Tr("This player is no longer on the server."), 404);
        }

        EditedPlayer edited = EditedPlayer.From(record, causes);
        string done = Changes.Apply(edited, request);
        PlayerRecord changed = edited.Save(record);
        return (request.Text("act") == "forgive" ? changed with { GrudgeHours = new Dictionary<string, double>() } : changed, done);
    }
}
