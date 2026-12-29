using GothicOnline.Api;
using GothicRoleplay.Players;
using GothicRoleplay.Players.Diary;

namespace GothicRoleplay;

/// <summary>The diary of players: whatever they get or lose is written down with its cause.</summary>
public sealed partial class Gamemode
{
    /// <summary>Things nobody picks up are not remembered forever.</summary>
    private const int MostOrigins = 5000;

    private readonly DiaryCauses causes = new();
    private readonly Dictionary<GroundItemId, DiaryCause> origins = [];

    private void StartDiaries() => server.Events.CharacterDied.Subscribe(e =>
    {
        if (e.Victim is Player player && TryCharacter(player, out PlayerCharacter? character) && !character.IsUnconscious)
        {
            DiaryCause killer = e.Killer switch
            {
                Player other => new DiaryCause("player", other.Name),
                Npc npc when director.AgentOf(npc) is { } agent => new DiaryCause("kill", agent.Key),
                _ => DiaryCause.None,
            };
            character.Diary.Note(DiaryKinds.Death, "", 1, 1, killer);
        }
    });

    /// <summary>From now on changes are written down. Items restored earlier are not a change.</summary>
    private void OpenDiary(Player player, PlayerCharacter character)
    {
        if (store is null)
        {
            return;
        }

        character.OpenDiary();
        // After a reload the ledger comes from the save and does not know its owner yet.
        if (character.KeepsBody && ledgers.TryGetValue(player.Id, out ItemLedger? ledger))
        {
            Follow(ledger, character);
        }
    }

    private static ItemLedger LedgerOf(PlayerCharacter character)
    {
        var ledger = new ItemLedger();
        Follow(ledger, character);
        return ledger;
    }

    private static void Follow(ItemLedger ledger, PlayerCharacter character) =>
        ledger.Changed += (item, change, left) => character.Diary.Note(DiaryKinds.Item, item.ToUpperInvariant(), change, left);

    private static void NoteGuild(PlayerCharacter character, string guild) => character.Diary.Note(DiaryKinds.Guild, guild, 1, 1);

    private void RememberOrigin(GroundItem item, string source, string detail)
    {
        if (origins.Count >= MostOrigins)
        {
            origins.Clear();
        }

        origins[item.Id] = new DiaryCause(source, detail);
    }

    /// <summary>Where the thing taken from the ground comes from: a player, an animal, a field or just the ground.</summary>
    private DiaryCause OriginOf(GroundItemId item)
    {
        if (origins.TryGetValue(item, out DiaryCause origin))
        {
            return origin;
        }

        foreach ((string id, FieldState field) in fields)
        {
            if (IndexOf(field, item) >= 0)
            {
                return new DiaryCause("field", id);
            }
        }

        return new DiaryCause("ground");
    }
}
