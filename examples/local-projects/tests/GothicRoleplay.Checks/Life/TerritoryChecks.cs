using GothicOnline;
using GothicRoleplay.Agents;
using GothicRoleplay.Generation;
using GothicRoleplay.Relations;
using GothicRoleplay.WorldData;

/// <summary>Whose land it is and how groups remember what a player did.</summary>
static class TerritoryChecks
{
    public static void Run(BehaviorContent content, Action<string, bool> check)
    {
        Dictionary<string, CommunityDef> places = new()
        {
            ["town"] = new() { Territory = [new() { X = 0, Z = 0, Radius = 5000 }] },
            ["sewers"] = new() { Territory = [new() { X = 0, Z = 0, Radius = 2000, MaxY = -400 }] },
            ["camp"] = new() { Territory = [new() { X = 4000, Z = 0, Radius = 1000 }] },
            ["nobody"] = new(),
        };
        check("Territory: town", Territories.Find(places, new Position(100, 0, 100)) == "town");
        check("Territory: under the town", Territories.Find(places, new Position(100, -600, 100)) == "sewers");
        check("Territory: a camp inside", Territories.Find(places, new Position(4000, 0, 0)) == "camp");
        check("Territory: nobody's land", Territories.Find(places, new Position(9000, 0, 0)) == "");
        Position edge = new(-5200, 0, 0);
        check("Territory: the edge does not flicker", Territories.Find(places, edge) == "" && Territories.Find(places, edge, "town") == "town"
            && Territories.Find(places, new Position(-5600, 0, 0), "town") == "");

        Visits(check);

        const Attitude Friend = Attitude.Friend, Hostile = Attitude.Hostile, Attack = Attitude.Attack;
        check("Hostile people wait for a weapon", !Hostility.IsEnemyOnSight(Hostile, false) && Hostility.IsEnemyOnSight(Hostile, true) && Hostility.IsEnemyOnSight(Attack, false));
        check("Drawn weapon: enemies attack together", Hostility.ToDrawnWeapon(Hostile, Hostile, false) == WeaponReaction.GroupAttacks
            && Hostility.ToDrawnWeapon(Hostile, Friend, false) == WeaponReaction.GroupAttacks);
        check("Drawn weapon: a personal enemy attacks alone", Hostility.ToDrawnWeapon(Attitude.Neutral, Hostile, false) == WeaponReaction.AttacksAlone);
        check("Drawn weapon: others only warn", Hostility.ToDrawnWeapon(Attitude.Cold, Attitude.Cold, false) == WeaponReaction.None
            && Hostility.ToDrawnWeapon(Friend, Friend, false) == WeaponReaction.None);
        check("Drawn weapon: a fight goes on", Hostility.ToDrawnWeapon(Attack, Attack, true) == WeaponReaction.KeepsFighting);

        Settings settings = content.Settings;
        check("Settings: community of a faction", settings.CommunityOf("fac_guards") == "FAC_KHORINIS" && settings.CommunityOf("FAC_MERCENARIES") == "FAC_ONAR" && settings.CommunityOf("FAC_PREDATORS") == "");
        check("Settings: kinds are codes", settings.Communities.Values.All(place => place.Kind.Length > 0 && place.Kind.All(char.IsAsciiLetterLower)));
        foreach ((string id, CommunityDef place) in settings.Communities.Where(pair => pair.Value.Territory.Count > 0))
        {
            Resident[] people = [.. content.Khorinis.Residents.Where(resident => settings.CommunityOf(resident.Faction) == id)];
            int home = people.Count(person => person.Day.Any(task => Territories.Find(settings.Communities, task.Position) == id));
            check($"Territory of {id}: {home} of {people.Length} live there", home >= people.Length * 0.7);
        }
    }

    private static void Visits(Action<string, bool> check)
    {
        TerritoryVisit visit = new();
        double clock = 100;
        Attitude attitude = Attitude.Neutral;

        // Stays there for this long, looked at twice a second like on the server. How many times the player was told.
        int Stay(string community, double seconds)
        {
            int told = 0;
            for (double passed = 0; passed < seconds; passed += 0.5, clock += 0.5)
            {
                told += visit.Enter(community, TimeSpan.FromSeconds(clock), _ => attitude) ? 1 : 0;
            }

            return told;
        }

        check("Territory news: not at a login on the spot", Stay("farm", 600) == 0 && visit.Community == "farm");
        check("Territory news: not after a step over the border", Stay("", 60) == 0 && Stay("farm", 60) == 0);
        check("Territory news: one wrong position does not count", Stay("town", 0.5) == 0 && Stay("farm", 5) == 0 && visit.Community == "farm");
        check("Territory news: once after a real absence", Stay("", 200) == 0 && Stay("farm", 600) == 1);
        check("Territory news: another land at once", Stay("town", 30) == 1 && Stay("farm", 30) == 0);
        attitude = Attitude.Hostile;
        check("Territory news: a changed relation waits for the next entry", Stay("farm", 30) == 0 && Stay("", 10) == 0 && Stay("farm", 30) == 1);
    }
}
