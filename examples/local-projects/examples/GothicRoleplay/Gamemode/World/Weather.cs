using GothicOnline.Api;
using GothicOnline.Commands;
using GothicRoleplay.Life;

namespace GothicRoleplay;

/// <summary>Rain, drawn for every day of the game. Fields grow faster in it and people get cold.</summary>
public sealed partial class Gamemode
{
    private Rain? rain;
    private int weatherMinute = int.MaxValue;

    private bool IsRaining => rain?.FallsAt(MinuteOfDay) is true;

    private double RainGrowth => IsRaining ? LifeBook.Rules.Weather.Growth : 1;

    private void StartWeather() => server.Events.Tick.Subscribe(_ =>
    {
        // The clock has passed midnight, or the server has just started.
        int minute = MinuteOfDay;
        if (minute < weatherMinute)
        {
            SetRain(Rain.Draw(LifeBook.Rules.Weather, Random.Shared));
        }

        weatherMinute = minute;
    });

    private void SetRain(Rain? drawn)
    {
        rain = drawn;
        try
        {
            Sky sky = server.Sky;
            sky.Weather = Weather.Rain;
            sky.DontRain = drawn is null;
            if (drawn is not null)
            {
                sky.SetRainStartTime(drawn.From, 0);
                sky.SetRainStopTime(drawn.To, 0);
            }

            server.Log(drawn is null ? "Weather: a dry day." : $"Weather: rain from {drawn.From}:00 to {drawn.To}:00.");
        }
        catch (GothicApiException error)
        {
            rain = null;
            server.Log($"Weather: the sky did not change: {error.Message}");
        }
    }

    [Command("weather", Permission = Accounts.AdminList.Permission, Description = "rain for three hours or a dry day: /weather rain, /weather dry")]
    private string ChangeWeather(Player caller, string? kind = null)
    {
        switch (kind?.ToLowerInvariant())
        {
            case "rain":
                int from = Math.Min(server.Time.Hour, 20);
                SetRain(new Rain(from, from + 3));
                return Tr("It is going to rain.");

            case "dry":
                SetRain(null);
                return Tr("The sky clears up.");

            default:
                return rain is null ? Tr("No rain today. /weather rain, /weather dry") : Tr($"Rain today from {rain.From}:00 to {rain.To}:00.");
        }
    }
}
