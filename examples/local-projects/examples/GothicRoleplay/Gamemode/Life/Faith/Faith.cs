using GothicOnline.Network;
using GothicRoleplay.Items;
using GothicRoleplay.Life;
using GothicRoleplay.Players;
using GothicRoleplay.Players.Diary;

namespace GothicRoleplay;

/// <summary>Shrines: a player follows one of the gods, prays for stamina and gets lasting gifts for strong faith.</summary>
public sealed partial class Gamemode
{
    private const string ShrineScheme = "INNOS";
    /// <summary>Whoever is further from the place of kneeling (cm) has got up.</summary>
    private const float PrayerRange = 200;

    private static readonly AnimationName KneelDown = new("T_STAND_2_PRAY");
    private static readonly AnimationName GetUp = new("T_PRAY_2_STAND");
    private static readonly PacketLimits FaithLimits = new(maximumBytes: 64, messagesPerSecond: 5);

    private readonly Dictionary<PlayerId, ShrineVisit> shrineVisits = [];

    /// <summary>A player with the window of a god open. At a statue the game itself plays the kneeling.</summary>
    private sealed class ShrineVisit(string god, Position at, bool isAtStatue)
    {
        public string God { get; } = god;
        public Position At { get; } = at;
        public bool IsAtStatue { get; } = isAtStatue;
        /// <summary>Null: the player does not pray now.</summary>
        public TimeSpan? DoneAt { get; set; }
    }

    private void StartFaith()
    {
        server.Network.Register<FaithMessage>();
        server.Network.On<ShrineMessage>((player, _) => KneelAtStatue(player), FaithLimits);
        server.Network.On<FaithActionMessage>((player, message) => ActAtShrine(player, message.Action), FaithLimits);
        server.Events.Tick.Subscribe(e => UpdatePrayers(e.Elapsed));
        server.Events.PlayerDisconnected.Subscribe(e => shrineVisits.Remove(e.Player.Id));
        server.Events.CharacterDamaged.Subscribe(e =>
        {
            if (e.Victim is Player player)
            {
                LeaveShrine(player);
            }
        });
    }

    private void KneelAtStatue(Player player)
    {
        if (!IsSameWorld(player.World.Value, director.Content.Settings.World)
            || director.Content.Stations.Nearest(ShrineScheme, player.Position) is not { } statue)
        {
            return;
        }

        string god = LifeBook.Gods
            .FirstOrDefault(entry => entry.Value.Statues.Contains(statue.Model, StringComparer.OrdinalIgnoreCase)).Key ?? "";
        VisitShrine(player, god, isAtStatue: true);
    }

    private void VisitShrine(Player player, string god, bool isAtStatue)
    {
        if (!LifeBook.Gods.ContainsKey(god)
            || !CanWork(player, out PlayerSheet? sheet)
            || sheet.Use is not null
            || rides.ContainsKey(player.Id)
            || conversations.ContainsKey(player.Id)
            || shrineVisits.ContainsKey(player.Id))
        {
            return;
        }

        var visit = new ShrineVisit(god, player.Position, isAtStatue);
        shrineVisits[player.Id] = visit;
        ShowShrine(player, visit);
    }

    private void ActAtShrine(Player player, string action)
    {
        if (!shrineVisits.TryGetValue(player.Id, out ShrineVisit? visit) || !TryCharacter(player, out PlayerCharacter? character))
        {
            return;
        }

        if (action == "close" || !CanWork(player, out _) || IsAway(player, visit))
        {
            LeaveShrine(player);
            return;
        }

        PlayerLife life = LifeOf(character);
        using DiaryCauses.Scope cause = causes.Begin("shrine", visit.God);
        switch (action)
        {
            case "follow" when visit.DoneAt is null && !life.Follows(visit.God):
                life.Follow(visit.God, DateTimeOffset.UtcNow);
                ApplyFaith(player);
                Notify(player, Tr($"From now on you follow {LifeBook.Gods[visit.God].Name}."));
                break;

            case "abandon" when visit.DoneAt is null && life.Follows(visit.God):
                life.Abandon();
                ApplyFaith(player);
                Notify(player, Tr("You turn away from your god. The gifts are gone."));
                break;

            case "pray" when visit.DoneAt is null && life.Follows(visit.God):
                BeginPrayer(player, visit);
                break;

            case "stop":
                StopPrayer(player, visit);
                break;
        }

        ShowShrine(player, visit);
    }

    private void LeaveShrine(Player player)
    {
        if (shrineVisits.Remove(player.Id, out ShrineVisit? visit))
        {
            StopPrayer(player, visit);
            server.Network.Send(player, new FaithMessage("", "", "", "", "", false, 0, 0, 0, 0, 0, "", [], [], []));
        }
    }

    private static bool IsAway(Player player, ShrineVisit visit) => player.Position.DistanceTo(visit.At).Centimeters > PrayerRange;

    private void ShowShrine(Player player, ShrineVisit visit)
    {
        if (!shrineVisits.ContainsKey(player.Id) || LifeOf(player) is not { } life)
        {
            return;
        }

        if (!LifeBook.Gods.TryGetValue(visit.God, out God? god))
        {
            LeaveShrine(player);
            return;
        }

        FaithRules rules = LifeBook.Rules.Faith;
        IReadOnlyDictionary<string, BonusDefinition> bonuses = director.Content.Items.Bonuses;
        bool isFollower = life.Follows(visit.God);
        TimeSpan left = (visit.DoneAt ?? TimeSpan.Zero) - server.Clock.Elapsed;
        server.Network.Send(player, new FaithMessage(
            god.Name,
            god.Title,
            god.Text,
            god.Style.ToString(),
            NameOfGod(life.God),
            isFollower,
            isFollower ? life.Faith : 0,
            rules.Most,
            life.PrayersLeft(DateTimeOffset.UtcNow),
            (int)Math.Round(rules.Stamina),
            visit.DoneAt is null ? 0 : Math.Max(1, (int)left.TotalMilliseconds),
            $"{bonuses[god.Blessing].Details()} ({Math.Round(bonuses[god.Blessing].Seconds / 60)} min)",
            [.. god.Perks.Select(perk => bonuses[perk.Bonus].Name)],
            [.. god.Perks.Select(perk => bonuses[perk.Bonus].Details())],
            [.. god.Perks.Select(perk => perk.Faith)]));
    }

    private string NameOfGod(string god) => LifeBook.Gods.TryGetValue(god, out God? known) ? known.Name : "";
}
