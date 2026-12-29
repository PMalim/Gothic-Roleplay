using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Players in the guard: they fine other players and take them to the cell, only on the land they serve.</summary>
public sealed partial class Gamemode
{
    private readonly Dictionary<(string Guard, string Fined), TimeSpan> finedAt = [];

    private bool IsOnDuty(Player player, PlayerCharacter character)
    {
        ServiceRules rules = LifeBook.Rules.Service;
        return rules.Guilds.Contains(director.GuildOf(character.Nickname), StringComparer.OrdinalIgnoreCase)
            && rules.Community.Equals(visits.GetValueOrDefault(player.Id)?.Community, StringComparison.OrdinalIgnoreCase)
            && !LifeOf(character).Fines.ContainsKey(rules.Community);
    }

    private void Fine(Player guard, PlayerCharacter officer, Player fined, PlayerCharacter culprit, int gold, string reason)
    {
        ServiceRules rules = LifeBook.Rules.Service;
        if (gold < 1 || gold > rules.Fine || reason.Length == 0)
        {
            Notify(guard, Tr($"Write a reason and a fine from 1 to {rules.Fine} gold."));
            return;
        }

        TimeSpan now = server.Clock.Elapsed;
        if (finedAt.TryGetValue((officer.Key, culprit.Key), out TimeSpan last) && now - last < TimeSpan.FromMinutes(rules.Minutes))
        {
            Notify(guard, Tr("You have already fined this person a moment ago."));
            return;
        }

        finedAt[(officer.Key, culprit.Key)] = now;
        using var _ = causes.Begin("guard", officer.Nickname);
        LifeOf(culprit).AddFine(rules.Community, gold, DateTimeOffset.UtcNow);
        SavePlayer(fined, culprit);
        server.Log($"Guard: {officer.Nickname} fines {culprit.Nickname}: {gold}, {reason}");
        Notify(guard, Tr($"Fined: {gold} gold."));
        Notify(fined, Tr($"The guard fines you {gold} gold: {reason}"));
        if (LeaderOf(rules.Community) is { IsAlive: true } leader)
        {
            Notify(fined, Tr($"Fines are paid here to: {leader.Name}."));
        }
    }

    private void TakeToCell(Player guard, PlayerCharacter officer, Player culprit, PlayerCharacter character)
    {
        if (!MayArrest(character))
        {
            Notify(guard, Tr($"Only somebody with a fine of at least {LifeBook.Rules.Crime.ArrestAt} gold goes to the cell."));
            return;
        }

        server.Log($"Guard: {officer.Nickname} arrests {character.Nickname}");
        Imprison(culprit, character);
        SavePlayer(culprit, character);
        PayRound(guard, new WorkPay { Community = LifeBook.Rules.Service.Community, Gold = ArrestPay, Experience = ArrestPay });
        Notify(guard, Tr("The prisoner is in the cell. Your pay grows."));
    }

    private const int ArrestPay = 20;

    private bool MayArrest(PlayerCharacter character) =>
        LifeOf(character) is { Sentence: 0 } life && life.FineIn(LifeBook.Rules.Service.Community) >= LifeBook.Rules.Crime.ArrestAt;
}
