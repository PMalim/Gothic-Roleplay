using GothicRoleplay.Panel.Http;
using GothicRoleplay.Panel.Players;
using GothicRoleplay.Persistence;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Panel: addresses that show players and characters from the database.</summary>
public sealed partial class Gamemode
{
    private void AddPlayerRoutes(PanelRoutes routes)
    {
        routes.Get("/api/player", async request => await ShowPlayer(request));
        routes.Get("/api/player/diary", async request => new { entries = await ReadDiary(request) });
        routes.Get("/api/players", async request => new
        {
            players = store is null ? [] : await store.Search(request.Query("search").Trim()),
        });
        routes.Post("/api/account/code", async request => new { text = await RenewCode(request) });
        routes.Post("/api/player/act", async request => new { text = await ActOnPlayer(request) });
    }

    /// <summary>
    /// For a player who lost both the password and the code: the administrator gives a new code and the player sets the
    /// password.
    /// </summary>
    private async Task<string> RenewCode(PanelRequest request)
    {
        if (store is null)
        {
            throw new PanelException(Tr("Accounts only work with a database."));
        }

        string code = Accounts.Secrets.NewCode();
        string hash = Accounts.Secrets.Hash(Accounts.Secrets.PlainCode(code));
        string key = request.DemandText("key");
        string login = await store.Ask(accounts => accounts.ReplaceCodeAsync(key, hash)) ?? throw new PanelException(Tr("This character has no account yet."));
        await game.Do(() => Report(request, Tr($"new recovery code of the account '{login}'")));
        return Tr($"User name: {login}. New code: {code}");
    }

    private Player? PlayerWithKey(string key) =>
        server.Players.FirstOrDefault(player => characters.GetValueOrDefault(player.Id)?.Key == key);

    private Player PlayerWith(int id) =>
        server.Players.FirstOrDefault(player => player.Id.Value == id) ?? throw new PanelException(Tr("This player is no longer on the server."), 404);

    /// <summary>By the number on the server, or by the key of the character, which also works for somebody away.</summary>
    private async Task<object> ShowPlayer(PanelRequest request)
    {
        string key = request.Query("key");
        (string Key, object Sheet)? present = await game.Ask<(string, object)?>(() =>
        {
            Player? player = key.Length > 0 ? PlayerWithKey(key) : PlayerWith((int)request.QueryNumber("id"));
            if (player is null)
            {
                return null;
            }

            if (!TryCharacter(player, out PlayerCharacter? character))
            {
                return ("", PanelReply.Freeze(new { player.Name, id = player.Id.Value, isOnline = true, isChoosing = true }));
            }

            // What waits for the next save belongs to the diary too.
            SavePlayer(player, character);
            return (character.Key, PanelReply.Freeze(DescribePlayer(Edited(player, character), player)));
        });
        if (present is { } found)
        {
            return new { player = found.Sheet, origins = store is null || found.Key.Length == 0 ? [] : await store.ReadItemOrigins(found.Key) };
        }

        PlayerRecord record = await LoadAway(key);
        return new
        {
            player = await game.Describe(() => DescribePlayer(EditedPlayer.From(record, causes), null)),
            origins = await store!.ReadItemOrigins(key),
        };
    }

    private async Task<PlayerRecord> LoadAway(string key) =>
        (store is null ? null : await store.Load(key)) ?? throw new PanelException(Tr("This character no longer exists."), 404);

    private async Task<IReadOnlyList<SavedDiaryEntry>> ReadDiary(PanelRequest request)
    {
        if (store is null)
        {
            return [];
        }

        string[] kinds = request.Query("kinds").Split(',', StringSplitOptions.RemoveEmptyEntries);
        long before = request.Query("before").Length > 0 ? request.QueryWhole("before") : 0;
        return await store.ReadDiary(new DiaryQuery(request.Query("key"), kinds, request.Query("subject"), before));
    }

    private EditedPlayer Edited(Player player, PlayerCharacter character)
    {
        ItemLedger? ledger = ledgers.GetValueOrDefault(player.Id);
        return new EditedPlayer(character, ledger ?? new ItemLedger(), director.GuildOf(player.Name)) { HasItems = ledger is not null };
    }
}
