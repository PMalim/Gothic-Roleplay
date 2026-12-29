using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Sheep and other animals of a farm: a player can lead one, feed it or slaughter it, and the farm minds.</summary>
public sealed partial class Gamemode
{
    /// <summary>What the behaviour trees of animals call the player they follow.</summary>
    private const string HerderKey = "herder";
    private static readonly TimeSpan HerdPeriod = TimeSpan.FromSeconds(1);

    /// <summary>A blow the game has not carried out by then is given up.</summary>
    private static readonly TimeSpan SlaughterTime = TimeSpan.FromSeconds(3);
    /// <summary>More than any animal has.</summary>
    private const int DeadlyDamage = 100000;

    private readonly Herd<NpcAgent, PlayerId> herd = new();
    private readonly Dictionary<NpcAgent, (PlayerId Player, TimeSpan Until)> slaughters = [];
    private TimeSpan nextHerdCheck;

    private LivestockRules Livestock => LifeBook.Rules.Livestock;

    private void StartLivestock()
    {
        server.Events.CharacterDamaged.Subscribe(e =>
        {
            if (e.Attacker is Player player && e.Victim is Npc struck && director.AgentOf(struck) is { } beast)
            {
                if (beast.IsSlaughtered)
                {
                    e.Amount = DeadlyDamage;
                }

                WatchLivestock(player, beast);
            }
        });
        server.Events.CharacterDied.Subscribe(e =>
        {
            if (e.Victim is not Npc dead || director.AgentOf(dead) is not { } beast)
            {
                return;
            }

            if (e.Killer is Player killer)
            {
                MissLivestock(killer, beast);
            }

            herd.Forget(beast);
            slaughters.Remove(beast);
        });
        server.Events.Tick.Subscribe(e =>
        {
            CheckSlaughters(e.Elapsed);
            CheckHerd(e.Elapsed);
        });
    }

    /// <summary>The community an animal belongs to; empty: a wild one.</summary>
    private string OwnerOf(NpcAgent beast) =>
        packs.PackOf(beast) is { } id && LifeBook.Packs.TryGetValue(id, out BeastPack? pack) ? pack.Community : "";

    /// <summary>Whoever strikes an animal of a farm that is not their friend fights the farm, when somebody sees it.</summary>
    /// <returns>True: somebody has seen it.</returns>
    private bool WatchLivestock(Player player, NpcAgent beast)
    {
        string owner = OwnerOf(beast);
        return owner.Length > 0
            && TryCharacter(player, out PlayerCharacter? character)
            && !LivestockRules.MayKill(director.StandingIn(owner, character.Nickname))
            && CatchCrime(player, character, owner, LifeBook.Rules.Crime.WitnessRadius, Livestock.Fine, Tr("Leave our animals alone!"));
    }

    /// <summary>Nobody has seen the killing, but everybody saw with whom the animal had left.</summary>
    private void MissLivestock(Player player, NpcAgent beast)
    {
        string owner = OwnerOf(beast);
        if (owner.Length == 0 || herd.LeaderOf(beast) != player.Id || !TryCharacter(player, out PlayerCharacter? character))
        {
            return;
        }

        Standing standing = director.StandingIn(owner, character.Nickname);
        if (LivestockRules.MayKill(standing) || standing.Attitude == Attitude.Attack)
        {
            return;
        }

        using var _ = causes.Begin("prey", beast.Key);
        GainReputation(character, owner, Livestock.Missing);
        Notify(player, Tr("The farm knows who took this animal and that it has not come back."));
        SaveNow(player);
    }

    private void Lead(Player player, NpcAgent beast)
    {
        if (!herd.TryLead(beast, player.Id))
        {
            Notify(player, herd.LeaderOf(beast) is null ? Tr("You already lead another animal.") : Tr("It follows somebody else."));
            return;
        }

        beast.Board.Set(HerderKey, player);
        beast.Wake = true;
        Notify(player, Tr($"{beast.Name} follows you. Ctrl on it: let it go."));
    }

    /// <summary>It goes back to graze by itself, because its home has not changed.</summary>
    private void LetGo(NpcAgent beast)
    {
        herd.Release(beast);
        beast.Board.Remove(HerderKey);
        beast.Wake = true;
    }

    private void FeedLivestock(Player player, NpcAgent beast, string owner, string food)
    {
        TimeSpan now = server.Clock.Elapsed;
        if (!herd.IsHungry(beast, now, TimeSpan.FromMinutes(Livestock.HungryAfterMinutes))
            || !Livestock.Food.Contains(food, StringComparer.OrdinalIgnoreCase)
            || !TryCharacter(player, out PlayerCharacter? character)
            || !ledgers[player.Id].TryTake(food, 1))
        {
            return;
        }

        player.Inventory.Remove(new ItemInstance(food), 1);
        herd.Feed(beast, now);
        player.PlayAnimation(PickUp);
        int gained = Livestock.GainFor(director.StandingIn(owner, character.Nickname));
        if (gained > 0)
        {
            using var _ = causes.Begin("work", beast.Key);
            GainReputation(character, owner, gained);
            Notify(player, Tr($"{director.Content.Settings.Communities[owner].Label}: reputation +{gained}"));
        }

        SaveNow(player);
    }

    /// <summary>A real blow, as in a fight: only then the animal falls, and the usual events give the prey and the punishment.</summary>
    private void Slaughter(Player player, NpcAgent beast)
    {
        if (beast.Npc is not { } body || !slaughters.TryAdd(beast, (player.Id, server.Clock.Elapsed + SlaughterTime)))
        {
            return;
        }

        beast.IsSlaughtered = true;
        player.PlayAnimation(PickUp);
        player.Hit(body);
    }

    /// <summary>The game did not carry out the blow, e.g. the animal was not in sight of the client: it is dead all the same.</summary>
    private void CheckSlaughters(TimeSpan now)
    {
        if (slaughters.Count == 0)
        {
            return;
        }

        foreach ((NpcAgent beast, (PlayerId id, TimeSpan until)) in slaughters.Where(pair => now >= pair.Value.Until).ToArray())
        {
            slaughters.Remove(beast);
            Player? player = server.Players.FirstOrDefault(player => player.Id == id);
            if (!beast.IsAlive || !director.Agents.Contains(beast) || player is not { IsSpawned: true })
            {
                beast.IsSlaughtered = false;
                continue;
            }

            server.Log($"{beast.Name}: the blow of {player.Name} was not carried out, the body is removed.");
            if (!WatchLivestock(player, beast))
            {
                MissLivestock(player, beast);
            }

            TakePrey(player, beast);
            herd.Forget(beast);
            director.Remove(beast, player);
        }
    }

    /// <summary>An animal goes back when its player left, fell or got too far.</summary>
    private void CheckHerd(TimeSpan now)
    {
        if (now < nextHerdCheck)
        {
            return;
        }

        nextHerdCheck = now + HerdPeriod;
        foreach ((NpcAgent beast, PlayerId id) in herd.Led)
        {
            if (!beast.IsAlive || !director.Agents.Contains(beast))
            {
                herd.Forget(beast);
                continue;
            }

            Player? leader = server.Players.FirstOrDefault(player => player.Id == id);
            bool isNear = leader is { IsSpawned: true, IsDead: false }
                && director.IsPlaying(leader)
                && beast.Position.DistanceTo(leader.Position).Centimeters <= Livestock.LostAt;
            if (isNear)
            {
                continue;
            }

            LetGo(beast);
            if (leader is { IsSpawned: true })
            {
                Notify(leader, Tr($"{beast.Name} has lost you and goes back."));
            }
        }
    }
}
