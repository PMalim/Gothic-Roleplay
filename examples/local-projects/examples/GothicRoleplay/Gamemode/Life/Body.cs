using GothicRoleplay.Generation;
using GothicRoleplay.Life;

namespace GothicRoleplay;

/// <summary>Cold nights, rain and sleep.</summary>
public sealed partial class Gamemode
{
    /// <summary>A roof or a ceiling this far (cm) above the feet, but not the storey the player stands on.</summary>
    private const int LowestRoof = 180;
    private const int HighestRoof = 3000;

    private bool IsNight
    {
        get
        {
            Settings settings = director.Content.Settings;
            return Schedule.InRange(MinuteOfDay, Schedule.ParseMinutes(settings.NightFrom) % 1440, Schedule.ParseMinutes(settings.NightTo) % 1440);
        }
    }

    private int MinuteOfDay => server.Time.Hour * 60 + server.Time.Minute;

    private void WatchCold(Player player, PlayerLife life, int seconds, DateTimeOffset now)
    {
        ColdRules rules = LifeBook.Rules.Cold;
        bool isRaining = IsRaining;
        bool isFreezing = (IsNight || isRaining)
            && IsSameWorld(player.World.Value, director.Content.Settings.World)
            && life.Sentence == 0
            && !IsUnderRoof(player.Position)
            && !IsByFire(player.Position, rules);
        double perMinute = isFreezing ? rules.NightPerMinute * (isRaining ? rules.RainFactor : 1) : -rules.WarmPerMinute;
        bool wasChilled = life.IsChilled;
        bool isFrozen = life.Chill(perMinute * seconds / 60, now);
        if (!wasChilled && life.IsChilled)
        {
            Notify(player, Tr("You are cold and get tired faster. Find a roof or a fire."));
        }

        if (isFrozen && Random.Shared.NextDouble() < rules.Fever && life.FallIll(PlayerLife.Fever, now))
        {
            Notify(player, Tr("You have frozen through and are getting a fever. You need a healer or time."));
        }
    }

    private bool IsUnderRoof(Position place) => heights.Value?.LevelsAt(place.X, place.Z)
        .Any(level => level > place.Y + LowestRoof && level < place.Y + HighestRoof) is true;

    private bool IsByFire(Position place, ColdRules rules) => director.Content.Stations.All.Any(station =>
        Math.Abs(station.Y - place.Y) <= ReachHeight
        && Math.Pow(station.X - place.X, 2) + Math.Pow(station.Z - place.Z, 2) <= rules.FireReach * rules.FireReach
        && rules.Fires.Exists(fire => station.Scheme.StartsWith(fire, StringComparison.OrdinalIgnoreCase)));
}
