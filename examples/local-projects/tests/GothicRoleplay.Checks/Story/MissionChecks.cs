using System.Text.Json;
using GothicRoleplay.Agents;
using GothicRoleplay.Definitions;
using GothicRoleplay.Generation;
using GothicRoleplay.Missions;
using GothicRoleplay.Players;
using GothicRoleplay.Relations;
using GothicRoleplay.Rules;

/// <summary>Missions: the player's log, goals, repeating, rewards and mistakes in the file.</summary>
static class MissionChecks
{
    private const string Lobart = "bau_950_lobart";
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    public static void Run(BehaviorContent content, Action<string, bool> check)
    {
        Log(check);
        Goals(check);
        Finds(check);
        FarmMissions(content, check);
        Repeats(check);
        Shipped(content, check);
        Rewards(content, check);
        Mistakes(content, check);
    }

    private static void Log(Action<string, bool> check)
    {
        var log = new MissionLog();
        check("Mission log: accept once", log.Accept("a") && !log.Accept("A") && log.IsActive("A"));
        check("Mission log: only a taken one can end", !log.Complete("b") && !log.IsDone("b"));
        check("Mission log: complete", log.Complete("a") && log.IsDone("A") && !log.IsActive("a") && !log.Accept("a"));
        check("Mission log: abandon and take again", log.Accept("b") && log.Abandon("b") && !log.Abandon("b") && log.Accept("b"));
        var restored = new MissionLog();
        restored.Accept("a");
        restored.Accept("c");
        restored.Restore(log.Save());
        check("Mission log: done wins over active", restored.IsDone("a") && restored.Active.Order().SequenceEqual(["b", "c"]));
        restored.Clear();
        check("Mission log: clear", restored.Save().Count == 0);
    }

    private static void Goals(Action<string, bool> check)
    {
        var mission = new MissionDefinition
        {
            Needs = { ["beet"] = 2 },
            Kills = { new MissionKills { Target = "wolf", Name = "Wilki", Count = 3 } },
            Tasks = { ["talked"] = "Porozmawiaj" },
        };
        var story = new FakeStory { Bag = { ["beet"] = 5 } };
        string Text() => string.Join(", ", MissionGoals.Of("m", mission, story, item => item).Select(goal => $"{goal.Name} {goal.Have}/{goal.Need}"));
        check("Goals: start", Text() == "beet 2/2, Wilki 0/3, Porozmawiaj 0/1" && !MissionGoals.AreMet("m", mission, story));
        story.Dialogues["talked"] = 1;
        story.Facts[MissionGoals.KillsFact("M", mission.Kills[0])] = 4;
        check("Goals: done", Text() == "beet 2/2, Wilki 3/3, Porozmawiaj 1/1" && MissionGoals.AreMet("m", mission, story));
        check("Goals: who counts", MissionGoals.Counts(mission.Kills[0], "wolf:burek", "x", "y") && MissionGoals.Counts(mission.Kills[0], "a", "wolf", "y") && !MissionGoals.Counts(mission.Kills[0], "a", "b", "c"));
    }

    private static void Finds(Action<string, bool> check)
    {
        var mission = new MissionDefinition
        {
            Needs = { ["wine"] = 2 },
            Crafts = { new MissionCraft { Recipe = "roast", Name = "Pieczeń", Count = 2 } },
            Finds = { new MissionFind { Item = "WINE", Model = "a" }, new MissionFind { Item = "wine", Model = "a" } },
        };
        var story = new FakeStory { Bag = { ["wine"] = 5 } };
        string Text() => string.Join(", ", MissionGoals.Of("m", mission, story, item => item).Select(goal => $"{goal.Name} {goal.Have}/{goal.Need}"));
        check("Finds: a bought one does not count", Text() == "wine 0/2, Pieczeń 0/2");
        story.Facts[MissionGoals.FoundFact("m", 1)] = 1;
        story.Facts[MissionGoals.CraftsFact("m", mission.Crafts[0])] = 1;
        check("Finds: one of two", Text() == "wine 1/2, Pieczeń 1/2" && !MissionGoals.AreMet("m", mission, story));
        story.Facts[MissionGoals.FoundFact("m", 0)] = 1;
        story.Facts[MissionGoals.CraftsFact("m", mission.Crafts[0])] = 3;
        check("Finds: all", Text() == "wine 2/2, Pieczeń 2/2" && MissionGoals.AreMet("m", mission, story));
        story.Bag["wine"] = 1;
        check("Finds: a lost one has to be brought anyway", Text() == "wine 1/2, Pieczeń 2/2");

        var character = new PlayerCharacter("k", "n");
        string found = MissionGoals.FoundFact("m", 0);
        string made = MissionGoals.CraftsFact("m", mission.Crafts[0]);
        MissionSteps.Start(character, "m", mission, again: false);
        character.Memory.Remember(found, 1, Now);
        character.Memory.Remember(made, 1, Now);
        character.Missions.Abandon("m");
        MissionSteps.Start(character, "m", mission, again: false);
        check("Finds: taken once, also after the mission is taken anew", character.Memory.Recall(found) == 1 && character.Memory.Recall(made) == 0);
        MissionSteps.Finish(character, "m");
        check("Finds: forgotten when the mission is finished", character.Memory.Recall(found) == 0);
    }

    /// <summary>Missions on Lobart's farm with hidden things and the campfire.</summary>
    private static void FarmMissions(BehaviorContent content, Action<string, bool> check)
    {
        MissionBook book = content.Missions;
        MissionFind wine = book.Missions["MIS_VINO_WINE"].Finds.Single();
        check("Farm missions: the wine has a guard next to it", wine.Guard is { Who: "npc:skolo" } guard && guard.Position.DistanceTo(wine.Position).Centimeters is > 150 and < 500);
        check("Farm missions: the guard exists", content.Khorinis.Find("npc:skolo") is { IsPlaced: false });
        foreach (string id in new[] { "MIS_VINO_WINE", "MIS_MALETH_SUPPER", "MIS_HILDA_RING", "MIS_LOBART_RAKES" })
        {
            check($"Farm missions: {id} is given and received by the same person", content.Dialogues.GiverOf(id).Length > 0 && content.Dialogues.GiverOf(id) == content.Dialogues.ReceiverOf(id));
        }

        MissionCraft roast = book.Missions["MIS_MALETH_SUPPER"].Crafts.Single();
        GothicRoleplay.Items.RecipeDefinition recipe = content.Items.Recipes[roast.Recipe];
        check("Farm missions: meat roasted over a campfire", recipe.Station == "STATION_CAMPFIRE" && content.Life.Spots.Values.Any(spot => spot.Station == recipe.Station));
        check("Farm missions: Maleth asks for what the recipe makes", book.Missions["MIS_MALETH_SUPPER"].Needs[recipe.Item] == roast.Count);
    }

    private static void Repeats(Action<string, bool> check)
    {
        var book = new MissionBook { Missions = { ["daily"] = new MissionDefinition { Repeat = new RepeatRule { Times = 2, Minutes = 60 } }, ["single"] = new MissionDefinition() } };
        var log = new MissionLog();
        var story = new FakeStory();
        string fact = MissionBook.DoneFact("daily");
        check("Mission repeat: the first time", book.CanTake("daily", log, story) && log.Accept("daily") && !book.CanTake("daily", log, story));
        log.Complete("daily");
        story.Remember(fact, 1);
        check("Mission repeat: not at once", !book.CanTake("daily", log, story));
        story.Ages[fact] = TimeSpan.FromMinutes(61);
        check("Mission repeat: after the break", book.CanTake("daily", log, story) && !log.Accept("daily") && log.Accept("daily", again: true));
        check("Mission repeat: still counts as done", log.IsDone("daily") && log.IsActive("daily") && !log.Save()["daily"]);

        var record = new PlayerRecord { Key = "k", Nickname = "n", Guild = "none", World = "W", Missions = log.Save(), Memory = [new MemoryEntry(fact, 1, Now)] };
        var loaded = new MissionLog();
        loaded.Restore(record.Missions);
        loaded.RestoreDone(MissionBook.DoneIn(record.Memory));
        check("Mission repeat: both survive a restart", loaded.IsDone("daily") && loaded.IsActive("daily"));

        check("Mission repeat: over again", log.Complete("daily") && log.Save()["daily"]);
        story.Remember(fact, 2);
        story.Ages[fact] = TimeSpan.FromDays(1);
        check("Mission repeat: not over the limit", !book.CanTake("daily", log, story));
        log.Accept("single");
        log.Complete("single");
        check("Mission repeat: a usual one is done once", !book.CanTake("single", log, story));
    }

    private static void Shipped(BehaviorContent content, Action<string, bool> check)
    {
        MissionBook book = content.Missions;
        check("Missions: who gives and who takes", content.Dialogues.GiverOf("MIS_HILDA_TURNIPS") == Lobart && content.Dialogues.ReceiverOf("MIS_HILDA_TURNIPS") == "bau_951_hilda" && content.Dialogues.GiverOf("MIS_MIRKA_HERBS") == "npc:bau_5001_mirka");
        foreach ((string id, MissionDefinition mission) in book.Missions)
        {
            bool isEnough = mission.Field.Length == 0
                || (mission.Needs.TryGetValue(book.Fields[mission.Field].Item, out int need) && need <= book.Fields[mission.Field].Points.Count);
            check($"Missions: {id} can be finished", isEnough);
            check($"Missions: {id} has a journal", mission.Journal.Length > 0 && mission.JournalDone.Length > 0);
        }
    }

    private static void Rewards(BehaviorContent content, Action<string, bool> check)
    {
        MissionBook book = content.Missions;
        var bonds = new PlayerRelations();
        var farmer = new NpcIdentity(Lobart, "Lobart", "Chłop", "FAC_LOBART", "FAC_LOBART");
        MissionReward reward = book.Missions["MIS_LOBART_TURNIPS"].Reward;
        bonds.Reward(farmer, reward.Affinity, reward.Reputation, content.Settings);
        check("Mission reward: bond and reputation", bonds.AffinityOf(Lobart) == reward.Affinity && bonds.ReputationIn("FAC_LOBART") == reward.Reputation);
        check("Mission reward: allies hear about it", bonds.ReputationIn("FAC_KHORINIS") == (int)Math.Round(reward.Reputation * 0.25));
        check("Mission reward: Lobart becomes a friend", content.Settings.Relations.AttitudeFor(bonds.AffinityOf(Lobart) + bonds.ReputationIn("FAC_LOBART")) == Attitude.Friend);
    }

    private static void Mistakes(BehaviorContent content, Action<string, bool> check)
    {
        var catalog = new RuleCatalog { Npcs = [Lobart], Items = content.Khorinis.Items.Keys, Communities = content.Settings.Communities.Keys, Dialogues = ["garnek"] };
        MissionBook Book(string mission) => JsonSerializer.Deserialize<MissionBook>($$"""{ "missions": { "x": {{mission}} } }""", Json.Options)!;
        void Refuses(string name, string mission)
        {
            try
            {
                MissionCheck.Demand(Book(mission), catalog);
                check("Missions reject: " + name, false);
            }
            catch (InvalidDataException error)
            {
                check($"Missions reject: {name} ({error.Message})", error.Message.StartsWith("mission 'x'"));
            }
        }

        MissionBook fresh = Book("""{ "title": "X", "needs": { "ITPL_BEET": 1 }, "tasks": { "garnek": "Garnek" } }""");
        MissionCheck.Demand(fresh, catalog);
        check("Missions: a new one waits for its dialogues", MissionCheck.Warnings(fresh, []).Count() == 2);
        Refuses("no title", "{}");
        Refuses("unknown item", """{ "title": "X", "needs": { "ITPL_NOTHING": 1 } }""");
        Refuses("unknown dialogue", """{ "title": "X", "tasks": { "garnki": "Garnek" } }""");
        Refuses("unknown target", """{ "title": "X", "kills": [{ "target": "nobody", "name": "Nikt" }] }""");
        const string Wine = """{ "item": "ITFO_WINE", "model": "ITFO_WINE.3DS" }""";
        Refuses("a hidden thing nobody asks for", $$"""{ "title": "X", "finds": [{{Wine}}] }""");
        Refuses("more asked for than hidden", $$"""{ "title": "X", "needs": { "ITFO_WINE": 2 }, "finds": [{{Wine}}] }""");
        Refuses("a hidden thing without a model", """{ "title": "X", "needs": { "ITFO_WINE": 1 }, "finds": [{ "item": "ITFO_WINE" }] }""");
        Refuses("an unknown guard", """{ "title": "X", "needs": { "ITFO_WINE": 1 }, "finds": [{ "item": "ITFO_WINE", "model": "a", "guard": { "who": "npc:nobody" } }] }""");
        Refuses("a craft without a name", """{ "title": "X", "crafts": [{ "recipe": "RECIPE_STEW" }] }""");
        Refuses("unknown field", """{ "title": "X", "field": "y" }""");
    }
}
