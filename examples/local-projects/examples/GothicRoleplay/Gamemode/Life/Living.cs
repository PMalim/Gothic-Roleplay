using GothicRoleplay.Items;
using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Everyday life of players (life.json): once a second it counts hunger, wounds, a sentence and shows changes.</summary>
public sealed partial class Gamemode
{
    private static readonly TimeSpan LifePeriod = TimeSpan.FromSeconds(1);

    private readonly Dictionary<PlayerId, LifeMessage> shownLives = [];
    private TimeSpan lifeAt;

    private LifeBook LifeBook => director.Content.Life;

    private PlayerLife LifeOf(PlayerCharacter character) => new(character.Memory, LifeBook.Rules);

    private PlayerLife? LifeOf(Player player) => TryCharacter(player, out PlayerCharacter? character) ? LifeOf(character) : null;

    private void StartLife()
    {
        server.Network.Register<LifeMessage>();
        lifeAt = server.Clock.Elapsed;
        StartPlaces();
        StartLifeWindows();
        StartCrimes();
        StartHunts();
        StartLivestock();
        StartVisits();
        StartRaids();
        StartStables();
        StartCompanies();
        StartGates();
        StartMeetings();
        StartEvents();
        StartWeather();
        StartFaith();
        server.Events.Tick.Subscribe(e =>
        {
            if (e.Elapsed - lifeAt >= LifePeriod)
            {
                int seconds = (int)(e.Elapsed - lifeAt).TotalSeconds;
                lifeAt += TimeSpan.FromSeconds(seconds);
                UpdateLives(seconds);
            }
        });
        server.Events.PlayerDisconnected.Subscribe(e => ForgetLife(e.Player.Id));
    }

    private void ForgetLife(PlayerId player)
    {
        shownLives.Remove(player);
        openWindows.Remove(player);
        ReturnHorse(player);
    }

    /// <summary>The player has just appeared in the world with the chosen character.</summary>
    private void EnterLife(Player player)
    {
        SendPlaces(player);
        built.SendAll(player);
        ApplyFaith(player);
        EnterCell(player);
        TellAboutLetters(player);
    }

    private void UpdateLives(int seconds)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        foreach (Player player in server.Players)
        {
            if (!TryCharacter(player, out PlayerCharacter? character) || !player.IsSpawned || !director.IsPlaying(player))
            {
                continue;
            }

            PlayerLife life = LifeOf(character);
            if (!player.IsDead)
            {
                life.Live(seconds, now);
                WatchWounds(player, life, now);
                WatchCell(player, life, seconds, now);
                WatchCold(player, life, seconds, now);
                WatchPatrol(player, character, life, now);
            }

            ShowLife(player, character, life);
        }
    }

    private void WatchWounds(Player player, PlayerLife life, DateTimeOffset now)
    {
        if (player.Health < player.MaxHealth * LifeBook.Rules.Ailments.WoundBelow && life.MinutesOf(PlayerLife.Wound) == 0)
        {
            life.FallIll(PlayerLife.Wound, now);
            Notify(player, Tr("You are badly wounded. Until somebody dresses the wound, you will get tired faster."));
        }
    }

    private void ShowLife(Player player, PlayerCharacter character, PlayerLife life)
    {
        LevelRules levels = LifeBook.Rules.Levels;
        int level = life.Level;
        var message = new LifeMessage(
            (short)level,
            life.Experience,
            levels.ExperienceFor(level),
            levels.ExperienceFor(level + 1),
            life.Points,
            (byte)Math.Round(life.Food),
            life.IsWellFed,
            life.IsHungry,
            (short)life.MinutesOf(PlayerLife.Wound),
            (short)life.MinutesOf(PlayerLife.Fever),
            life.Fines.Values.Sum(),
            life.Wages.Values.Sum(),
            life.Horse.Length > 0 ? NameOfHorse(life.Horse) : "",
            companies.Of(character.Key)?.Name ?? "",
            life.IsChilled,
            life.IsTired,
            life.God.Length > 0 ? $"{NameOfGod(life.God)}, {life.Faith}/{LifeBook.Rules.Faith.Most}" : "",
            IsOnDuty(player, character));
        LifeMessage? before = shownLives.GetValueOrDefault(player.Id);
        if (before == message)
        {
            return;
        }

        shownLives[player.Id] = message;
        server.Network.Send(player, message);
        if (before is { IsHungry: false } && message.IsHungry)
        {
            Notify(player, Tr("Your stomach is rumbling. Eat something, or your strength will return more slowly."));
        }

        if (before is { IsTired: false } && message.IsTired)
        {
            Notify(player, Tr("You have not slept for long. Find a bed, or you will get tired faster."));
        }
    }
}
