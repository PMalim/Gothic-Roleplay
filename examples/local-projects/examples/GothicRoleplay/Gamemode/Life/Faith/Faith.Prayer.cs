using GothicOnline.Network;
using GothicRoleplay.Items;
using GothicRoleplay.Life;
using GothicRoleplay.Players;
using GothicRoleplay.Players.Diary;

namespace GothicRoleplay;

/// <summary>A prayer: its time, its end and the gifts of the god.</summary>
public sealed partial class Gamemode
{
    private void BeginPrayer(Player player, ShrineVisit visit)
    {
        FaithRules rules = LifeBook.Rules.Faith;
        if (!TrySpendStamina(player, rules.Stamina))
        {
            Notify(player, TooTired);
            return;
        }

        visit.DoneAt = server.Clock.Elapsed + TimeSpan.FromSeconds(rules.Seconds);
        if (!visit.IsAtStatue)
        {
            player.PlayAnimation(KneelDown);
        }
    }

    private void UpdatePrayers(TimeSpan now)
    {
        if (shrineVisits.Count == 0)
        {
            return;
        }

        foreach (Player player in server.Players)
        {
            if (!shrineVisits.TryGetValue(player.Id, out ShrineVisit? visit))
            {
                continue;
            }

            if (!CanWork(player, out PlayerSheet? sheet) || IsAway(player, visit))
            {
                LeaveShrine(player);
            }
            else if (visit.DoneAt is { } doneAt && now >= doneAt)
            {
                StopPrayer(player, visit);
                EndPrayer(player, sheet, visit);
                ShowShrine(player, visit);
            }
        }
    }

    private void EndPrayer(Player player, PlayerSheet sheet, ShrineVisit visit)
    {
        if (!TryCharacter(player, out PlayerCharacter? character)
            || !LifeBook.Gods.TryGetValue(visit.God, out God? god)
            || LifeOf(character) is not { } life
            || !life.Follows(visit.God))
        {
            return;
        }

        using DiaryCauses.Scope cause = causes.Begin("shrine", visit.God);
        int before = life.Faith;
        int gained = life.Pray(DateTimeOffset.UtcNow);
        BonusDefinition blessing = director.Content.Items.Bonuses[god.Blessing];
        new PlayerItemUser(this, player, sheet).AddBonus(god.Blessing, blessing, "", blessing.Seconds);
        ApplyFaith(player);

        Notify(player, gained > 0 ? Tr($"{god.Name} has heard you. Faith +{gained}") : Tr($"{god.Name} blesses you, but your faith will not grow more today."));
        foreach (FaithPerk perk in god.Perks.Where(perk => perk.Faith > before && perk.Faith <= life.Faith))
        {
            Notify(player, Tr($"A gift of {god.Name}: {director.Content.Items.Bonuses[perk.Bonus].Name}"));
        }
    }

    private static void StopPrayer(Player player, ShrineVisit visit)
    {
        if (visit.DoneAt is null)
        {
            return;
        }

        visit.DoneAt = null;
        if (!visit.IsAtStatue && player.IsSpawned && !player.IsDead)
        {
            player.PlayAnimation(GetUp);
        }
    }

    /// <summary>The gifts of the god work next to the bonuses, without a time and without an icon.</summary>
    private void ApplyFaith(Player player)
    {
        if (!sheets.TryGetValue(player.Id, out PlayerSheet? sheet))
        {
            return;
        }

        PlayerLife? life = LifeOf(player);
        sheet.Bonuses.Lasting = life is not null && LifeBook.Gods.TryGetValue(life.God, out God? god)
            ? [.. god.Perks.Where(perk => perk.Faith <= life.Faith).Select(perk => director.Content.Items.Bonuses[perk.Bonus])]
            : [];
        ApplyAttributes(player);
    }
}
