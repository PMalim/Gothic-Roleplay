using System.Text.Json.Serialization;

namespace GothicRoleplay.Life;

/// <summary>A house with one owner. The owner pays the tax for the next days, otherwise the city sells the house again.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record House
{
    public string Name { get; init; } = "";
    public int Price { get; init; } = 1000;
    /// <summary>For so many real days the price and every tax pay.</summary>
    public double Days { get; init; } = 14;
    public int Tax { get; init; } = 100;
    /// <summary>The tax can be paid in advance for at most so many days.</summary>
    public double MostDays { get; init; } = 60;
    public int Level { get; init; }
    /// <summary>The owner may always rest in a bed this close (cm) to the place.</summary>
    public PointDef Bed { get; init; } = new();
    public double BedReach { get; init; } = 300;

    /// <summary>What the city gives back for a house that is sold.</summary>
    [JsonIgnore]
    public int Refund => Price / 2;

    internal void Check() => LifeCheck.Demand(
        Name.Length > 0 && Price >= 0 && Tax >= 0 && Days > 0 && MostDays >= Days && BedReach > 0,
        Tr("needs 'name', 'price' and 'tax' not negative, 'days' greater than zero and not more than 'mostDays'"));
}

/// <summary>life.json, spots of the kind Stall: goods of a player for others.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record StallRules
{
    public int Price { get; init; } = 25;
    /// <summary>For so many real hours one payment is enough.</summary>
    public double Hours { get; init; } = 24;
    public double MostHours { get; init; } = 72;
    /// <summary>The highest price of one piece.</summary>
    public int MostPrice { get; init; } = 10000;

    internal void Check() => LifeCheck.Demand(Price >= 0 && Hours > 0 && MostHours >= Hours && MostPrice >= 1, Tr("rules.stalls: 'hours' greater than zero and not more than 'mostHours', 'mostPrice' at least 1"));
}
