using System.Text.Json;
using GothicRoleplay.Agents;
using GothicRoleplay.Generation;
using GothicRoleplay.Items;
using GothicRoleplay.Rules;

/// <summary>Every requirement and action: read from JSON, met, not met, and wrong ones refused.</summary>
static class RuleChecks
{
    public static void Run(BehaviorContent content, Action<string, bool> check)
    {
        Examples(content.Catalog, check);
        Requirements(check);
        Actions(check);
        Mistakes(content.Catalog, check);
    }

    private static Requirement When(string json) => Requirement.Read(JsonDocument.Parse(json).RootElement);

    private static StoryActions Do(string json) => StoryActions.Read(JsonDocument.Parse(json).RootElement);

    private static void Examples(RuleCatalog catalog, Action<string, bool> check)
    {
        foreach (RuleKind<RequirementRule> kind in Requirement.Kinds)
        {
            check($"Requirement example: {kind.Name}", Works(() => When($$"""{ "{{kind.Name}}": {{kind.Example}} }""").Check(catalog)));
        }

        foreach (RuleKind<ActionRule> kind in StoryActions.Kinds)
        {
            check($"Action example: {kind.Name}", Works(() => Do($$"""{ "{{kind.Name}}": {{kind.Example}} }""").Check(catalog)));
        }
    }

    private static bool Works(Action read)
    {
        try
        {
            read();
            return true;
        }
        catch (Exception error) when (error is JsonException or InvalidDataException)
        {
            Console.WriteLine("  " + error.Message);
            return false;
        }
    }

    private static void Requirements(Action<string, bool> check)
    {
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // The requirement does not hold for a new player and holds after the change (or the other way round).
        void Turns(string name, string value, Action<FakeStory> change, bool before = false)
        {
            used.Add(name);
            Requirement when = When($$"""{ "{{name}}": {{value}} }""");
            var story = new FakeStory();
            bool first = when.IsMet(story);
            change(story);
            check($"Requirement: {name} {value}", first == before && when.IsMet(story) == !before);
        }

        Turns("item", """{ "bread": 2 }""", s => s.Bag["BREAD"] = 2);
        Turns("item", """["bread", "beer"]""", s => (s.Bag["bread"], s.Bag["beer"]) = (1, 1));
        Turns("noItem", "\"bread\"", s => s.Bag["bread"] = 1, before: true);
        Turns("gold", "50", s => s.Bag["ITMI_GOLD"] = 50);
        Turns("gold", """{ "max": 10 }""", s => s.Bag["ITMI_GOLD"] = 11, before: true);
        Turns("wears", """["a", "b"]""", s => s.Worn.Add("B"));
        Turns("attitude", "\"friend\"", s => s.Attitude = Attitude.Friend);
        Turns("score", "15", s => s.Scores[""] = 15);
        Turns("score", """{ "jan": { "max": 5 } }""", s => s.Scores["jan"] = 6, before: true);
        Turns("reputation", """{ "": 5, "FAC_KHORINIS": 5 }""", s => (s.Reputations[""], s.Reputations["FAC_KHORINIS"]) = (5, 5));
        Turns("affinity", "20", s => s.Affinities[""] = 20);
        Turns("affinity", """{ "jan": 20 }""", s => s.Affinities["jan"] = 25);
        Turns("reputation", """{ "FAC_KHORINIS": { "min": 5, "max": 9 } }""", s => s.Reputations["FAC_KHORINIS"] = 9);
        Turns("guild", "\"Gil_Mil\"", s => s.Guild = "GIL_MIL");
        Turns("talks", """{ "max": 1 }""", s => s.Talks[""] = 2, before: true);
        Turns("talks", """{ "jan": 2 }""", s => s.Talks["jan"] = 2);
        Turns("dialogue", """["npc:jan/a", "b"]""", s => (s.Dialogues["npc:jan/a"], s.Dialogues["b"]) = (1, 1));
        Turns("noDialogue", "\"npc:jan/a\"", s => s.Dialogues["npc:jan/a"] = 1, before: true);
        Turns("dialogueCount", """{ "npc:jan/a": 3 }""", s => s.Dialogues["npc:jan/a"] = 3);
        Turns("missionAvailable", "\"m\"", s => s.States["m"] = MissionState.Done, before: true);
        Turns("dead", "\"jan\"", s => s.Dead.Add("jan"));
        Turns("alive", "\"jan\"", s => s.Dead.Add("jan"), before: true);
        Turns("missionNew", "\"m\"", s => s.States["m"] = MissionState.Done, before: true);
        Turns("missionActive", "\"m\"", s => s.States["m"] = MissionState.Ready);
        Turns("missionReady", "\"m\"", s => s.States["m"] = MissionState.Ready);
        Turns("missionDone", "\"m\"", s => s.States["m"] = MissionState.Done);
        Turns("fact", """["a", "b"]""", s => (s.Facts["a"], s.Facts["b"]) = (1, 1));
        Turns("noFact", "\"a\"", s => s.Facts["a"] = 1, before: true);
        Turns("counter", """{ "beers": 3 }""", s => s.Facts["beers"] = 3);
        Turns("cooldown", """{ "fact": "gift", "minutes": 60 }""", s => s.Ages["gift"] = TimeSpan.FromMinutes(59), before: true);
        Turns("stats", """{ "strength": 30 }""", s => s.Stats[PlayerAttribute.Strength] = 30);
        Turns("health", """{ "max": 50 }""", s => s.Health = 50);
        Turns("armed", "true", s => s.IsArmed = true);
        Turns("recipe", "\"RECIPE_DAGGER\"", s => s.Recipes.Add("RECIPE_DAGGER"));
        Turns("bonus", "\"BONUS_DRUNK\"", s => s.Bonuses.Add("BONUS_DRUNK"));
        Turns("playHours", "5", s => s.PlayHours = 5.5);
        Turns("hours", """["20:00", "06:00"]""", s => s.Minute = 60);
        Turns("uses", """["STOVE", "ITFO_BOOZE"]""", s => s.Activity = "ITFO_BOOZE");
        Turns("chance", "0.3", s => s.Luck = 0.1);
        Turns("area", "\"AREA_LOBART_FIELD_01\"", s => s.Areas.Add("AREA_LOBART_FIELD_01"));
        Turns("beasts", "\"VISIT_LOBART_WOLVES\"", s => s.Beasts.Add("VISIT_LOBART_WOLVES"));
        Turns("bounty", "\"VISIT_LOBART_WOLVES\"", s => s.Facts["bounty:VISIT_LOBART_WOLVES"] = 1);
        Turns("any", """[{ "gold": 5 }, { "guild": "GIL_MIL" }]""", s => s.Guild = "GIL_MIL");
        Turns("not", """{ "guild": "GIL_MIL" }""", s => s.Guild = "GIL_MIL", before: true);
        Turns("level", "3", s => s.Level = 3);
        Turns("points", "5", s => s.Points = 5);
        Turns("leader", "true", s => s.IsLeader = true);
        Turns("leader", "false", s => s.IsLeader = true, before: true);
        Turns("fine", """{ "min": 1 }""", s => s.Fines[""] = 10);
        Turns("fine", """{ "FAC_KHORINIS": { "min": 1 } }""", s => s.Fines["FAC_KHORINIS"] = 10);
        Turns("wage", """{ "min": 1 }""", s => s.Wages[""] = 1);
        Turns("ill", "true", s => s.IsIll = true);
        Turns("rents", "\"ROOM_LOBART_BARN\"", s => s.Rooms.Add("ROOM_LOBART_BARN"));
        Turns("horse", "false", s => s.HasHorse = true, before: true);
        Turns("onPatrol", "true", s => s.IsOnPatrol = true);
        Turns("pocket", """{ "min": 40, "max": 69 }""", s => s.PocketChance = 50);
        check("Requirement: all kinds covered", Requirement.Kinds.All(kind => used.Contains(kind.Name)));

        Requirement both = When("""{ "gold": 5, "guild": "GIL_MIL" }""");
        check("Requirement: all must hold", !both.IsMet(new FakeStory { Guild = "GIL_MIL" }) && When("{}").IsMet(new FakeStory()));
        var waited = new FakeStory();
        waited.Ages["gift"] = TimeSpan.FromMinutes(61);
        check("Requirement: cooldown passes", When("""{ "cooldown": { "fact": "gift", "minutes": 60 } }""").IsMet(waited));
    }

    private static void Actions(Action<string, bool> check)
    {
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Does(string name, string value, Func<FakeStory, bool> isDone, Action<FakeStory>? prepare = null)
        {
            used.Add(name);
            var story = new FakeStory();
            prepare?.Invoke(story);
            StoryActions actions = Do($$"""{ "{{name}}": {{value}} }""");
            bool canRun = actions.CanRun(story);
            actions.Run(story);
            check($"Action: {name} {value}", canRun && isDone(story));
        }

        Does("give", """{ "bread": 2 }""", s => s.Bag["bread"] == 2);
        Does("take", "\"bread\"", s => s.Bag["bread"] == 1, s => s.Bag["bread"] = 2);
        Does("gold", "10", s => s.Bag["ITMI_GOLD"] == 10);
        Does("gold", "-10", s => s.Bag["ITMI_GOLD"] == 5, s => s.Bag["ITMI_GOLD"] = 15);
        Does("affinity", "-3", s => s.Affinities[""] == -3);
        Does("affinity", """{ "jan": 5 }""", s => s.Affinities["jan"] == 5);
        Does("reputation", """{ "FAC_KHORINIS": 4 }""", s => s.Reputations["FAC_KHORINIS"] == 4);
        Does("guild", "\"GIL_MIL\"", s => s.Guild == "GIL_MIL");
        Does("attack", "true", s => s.Calls.Single() == "attack");
        Does("startMission", "\"m\"", s => s.States["m"] == MissionState.Active);
        Does("finishMission", "\"m\"", s => s.States["m"] == MissionState.Done, s => s.States["m"] = MissionState.Ready);
        Does("abandonMission", "\"m\"", s => s.States.Count == 0, s => s.States["m"] = MissionState.Active);
        Does("remember", """["a", "b"]""", s => s.Facts["a"] == 1 && s.Facts["b"] == 1);
        Does("forget", "\"a\"", s => s.Facts.Count == 0, s => s.Facts["a"] = 1);
        Does("forgetDialogue", "\"npc:jan/a\"", s => s.Dialogues.Count == 0, s => s.Dialogues["npc:jan/a"] = 1);
        Does("count", """{ "beers": 2 }""", s => s.Facts["beers"] == 3, s => s.Facts["beers"] = 1);
        Does("heal", "50", s => s.Calls.Single() == nameof(HealthEffect));
        Does("raise", """{ "strength": 2, "bow": 1 }""", s => s.Calls.Count == 2 && s.Calls[0] == nameof(RaiseEffect));
        Does("learn", "\"RECIPE_DAGGER\"", s => s.Calls.Single() == nameof(RecipeEffect));
        Does("effects", """[{ "type": "bonus", "bonus": "BONUS_SPRINT" }]""", s => s.Calls.Single() == nameof(BonusEffect));
        Does("teleport", """{ "x": 1, "y": 2, "z": 3 }""", s => s.Calls.Single() == "teleport");
        Does("market", "\"hilda\"", s => s.Calls.Single() == "market hilda");
        Does("end", "true", s => s.Calls.Count == 0);
        Does("notice", "\"x\"", s => s.Calls.Single() == "notice x");
        Does("shout", "\"x\"", s => s.Calls.Single() == "shout x");
        Does("npcAnimation", "\"T_YES\"", s => s.Calls.Single() == "npc T_YES");
        Does("playerAnimation", "\"T_YES\"", s => s.Calls.Single() == "player T_YES");
        Does("experience", "50", s => s.Calls.Single() == "experience 50");
        Does("points", "-5", s => s.Points == 1, s => s.Points = 6);
        Does("payWage", "true", s => s.Wages.Count == 0, s => s.Wages[""] = 5);
        Does("payBounty", "\"VISIT_LOBART_WOLVES\"", s => s.Facts.Count == 0, s => s.Facts["bounty:VISIT_LOBART_WOLVES"] = 2);
        Does("payFine", "true", s => s.Fines.Count == 0 && s.Bag["ITMI_GOLD"] == 5, s => { s.Fines[""] = 10; s.Bag["ITMI_GOLD"] = 15; });
        Does("jail", "true", s => s.Calls.Single() == "jail", s => s.Fines[""] = 10);
        Does("cure", "true", s => !s.IsIll, s => s.IsIll = true);
        Does("rent", "\"ROOM_LOBART_BARN\"", s => s.Rooms.Count == 1);
        Does("horse", "\"npc:horse\"", s => s.HasHorse);
        Does("patrol", "\"PATROL_CITY\"", s => s.IsOnPatrol);
        Does("pickpocket", "true", s => s.Calls.Single() == "pickpocket", s => s.PocketChance = 50);
        check("Action: a fine needs the gold and points need points", !Do("""{ "payFine": true }""").CanRun(new FakeStory { Fines = { [""] = 10 } }) && !Do("""{ "points": -5 }""").CanRun(new FakeStory { Points = 4 }));
        check("Action: all kinds covered", StoryActions.Kinds.All(kind => used.Contains(kind.Name)));

        var poor = new FakeStory();
        poor.Bag["ITMI_GOLD"] = 15;
        check("Action: costs add up", !Do("""[{ "gold": -10 }, { "take": { "ITMI_GOLD": 10 } }]""").CanRun(poor) && Do("""{ "gold": -15 }""").CanRun(poor));
        check("Action: only a new mission starts", !Do("""{ "startMission": "m" }""").CanRun(new FakeStory { States = { ["m"] = MissionState.Done } }));
        check("Action: a repeated mission starts again", Do("""{ "startMission": "m" }""").CanRun(new FakeStory { States = { ["m"] = MissionState.Done }, Repeated = { "m" } }));
        check("Action: only a ready mission ends", !Do("""{ "finishMission": "m" }""").CanRun(new FakeStory { States = { ["m"] = MissionState.Active } }));
    }

    private static void Mistakes(RuleCatalog catalog, Action<string, bool> check)
    {
        void Refuses(string name, Action read, string hint)
        {
            try
            {
                read();
                check($"Rules refuse: {name}", false);
            }
            catch (Exception error) when (error is JsonException or InvalidDataException)
            {
                check($"Rules refuse: {name} ({error.Message})", error.Message.Contains(hint));
            }
        }

        Refuses("typo in a requirement", () => When("""{ "atitude": "friend" }"""), "attitude");
        Refuses("typo in an action", () => Do("""{ "giv": "x" }"""), "give");
        Refuses("wrong shape", () => When("""{ "gold": "much" }"""), "gold");
        Refuses("unknown attitude", () => When("""{ "attitude": "love" }"""), "friend");
        Refuses("zero items", () => Do("""{ "give": { "x": 0 } }"""), "greater than zero");
        Refuses("bad hour", () => When("""{ "hours": ["8", "9:00"] }"""), "HH:MM");
        Refuses("unknown item", () => When("""{ "item": "ITFO_BEERR" }""").Check(catalog), "ITFO_BEER");
        Refuses("unknown mission inside any", () => When("""{ "any": [{ "missionDone": "MIS_LOBART_TURNIP" }] }""").Check(catalog), "MIS_LOBART_TURNIPS");
        Refuses("unknown dialogue", () => When("""{ "dialogue": "DIA_MIRKA_HELPP" }""").Check(catalog), "DIA_MIRKA_HELP");
        Refuses("unknown person", () => When("""{ "dead": "bau_950_lobar" }""").Check(catalog), "bau_950_lobart");
    }
}
