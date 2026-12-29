namespace GothicRoleplay.Generation;

/// <summary>From what distance (cm) a player is heard.</summary>
public sealed class SpeechSettings
{
    public float Whisper { get; init; } = 300;
    public float Say { get; init; } = 1200;
    public float Shout { get; init; } = 4500;
}

/// <summary>How often an NPC greets a player it knows and likes.</summary>
public sealed class GreetingRules
{
    /// <summary>The same character greets the same player at most once in this many real minutes.</summary>
    public double Minutes { get; init; } = 15;
    /// <summary>From this distance (cm).</summary>
    public double Radius { get; init; } = 500;
    /// <summary>A pause between greetings of one player by different characters, so a crowd does not wave all at once.</summary>
    public double PauseSeconds { get; init; } = 6;

    public void Check()
    {
        if (Minutes < 0 || Radius <= 0 || PauseSeconds < 0)
        {
            throw new InvalidDataException(Tr("settings.json, greetings: 'radius' must be greater than zero, and the rest cannot be negative."));
        }
    }
}

/// <summary>When NPCs bring unconscious players round.</summary>
public sealed class RescueRules
{
    /// <summary>Only characters that like the player at least so much.</summary>
    public Agents.Attitude Attitude { get; init; } = Agents.Attitude.Friend;
    /// <summary>From this distance (cm).</summary>
    public double Radius { get; init; } = 2000;
    /// <summary>They notice after this time, so that other players can be first.</summary>
    public double AfterSeconds { get; init; } = 8;
    /// <summary>Health of the player who gets up, in percent of the maximum.</summary>
    public double HealthPercent { get; init; } = 25;

    public void Check()
    {
        if (Attitude >= Agents.Attitude.Hostile || Radius <= 0 || AfterSeconds < 0 || HealthPercent is <= 0 or > 100)
        {
            throw new InvalidDataException(Tr("settings.json, rescue: 'attitude' is friend, neutral or cold, 'radius' greater than zero, 'afterSeconds' not negative and 'healthPercent' from 1 to 100."));
        }
    }
}

/// <summary>Stamina of players: how much they have, what tires them and how it returns.</summary>
public sealed class StaminaRules
{
    public double Max { get; init; } = 100;
    /// <summary>How much returns per second of rest.</summary>
    public double PerSecond { get; init; } = 0.5;
    /// <summary>It starts to return this many seconds after an effort.</summary>
    public double RestAfterSeconds { get; init; } = 3;
    /// <summary>Cost of gathering one piece from a field.</summary>
    public double Gather { get; init; } = 3;
    /// <summary>Cost of a second of work at a station.</summary>
    public double WorkPerSecond { get; init; } = 1.5;

    public double CostOf(Items.RecipeDefinition recipe) => recipe.Seconds * WorkPerSecond;

    public void Check()
    {
        if (Max is < 1 or > 10_000 || PerSecond < 0 || RestAfterSeconds < 0 || Gather < 0 || WorkPerSecond < 0)
        {
            throw new InvalidDataException(Tr("settings.json, stamina: 'max' from 1 to 10000, and the rest cannot be negative."));
        }
    }
}

public sealed class GuildDef
{
    public string Label { get; init; } = "";
    /// <summary>Faction of NPCs → friend / neutral / cold (distrustful) / hostile (do not talk).</summary>
    public Dictionary<string, Agents.Attitude> Attitudes { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class StartItem
{
    public string Item { get; init; } = "";
    /// <summary>Replacement for a woman, e.g. a dress instead of a man's outfit.</summary>
    public string Female { get; init; } = "";
    public int Amount { get; init; } = 1;
    /// <summary>Put on at once: a weapon, an outfit or jewellery.</summary>
    public bool Wear { get; init; }
}

public sealed class PointDef
{
    public float X { get; init; }
    public float Y { get; init; }
    public float Z { get; init; }
    public float Angle { get; init; }
    public Position ToPosition() => new(X, Y, Z);
}
