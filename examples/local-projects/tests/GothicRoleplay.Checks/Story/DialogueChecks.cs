using System.Text.Json;
using GothicRoleplay.Agents;
using GothicRoleplay.Definitions;
using GothicRoleplay.Dialogues;
using GothicRoleplay.Dialogues.Memory;
using GothicRoleplay.Generation;
using GothicRoleplay.Players;
using GothicRoleplay.Rules;

/// <summary>How a flat list of dialogues becomes a talk: who says what, once or again, answers and prices.</summary>
static class DialogueChecks
{
    private static readonly DialogueSpeaker Jan = new() { Key = "npc:jan", Profession = "BAU", Faction = "FAC_LOBART", Community = "FAC_LOBART", Name = "Jan", Label = "Chłop", Place = "Farma" };

    public static void Run(BehaviorContent content, Action<string, bool> check)
    {
        Choosing(check);
        Repeating(check);
        Answers(check);
        Words(check);
        Memory(check);
        Mistakes(content, check);
    }

    private static DialogueBook Book(string dialogues) =>
        JsonSerializer.Deserialize<DialogueBook>($$"""{ "dialogues": {{{dialogues}}} }""", Json.Options)!;

    private static string[] Ids(DialogueBook book, FakeStory story, string after = "") => [.. book.Choices(Jan, story, after).Select(line => line.Id)];

    private static void Choosing(Action<string, bool> check)
    {
        DialogueBook book = Book("""
            "all": { "player": "Kim jesteś?", "text": "1" },
            "farmers": { "who": ["BAU"], "player": "Co słychać?", "text": "2", "order": -5 },
            "jan": { "who": ["npc:jan"], "player": "kim jesteś?", "text": "3", "once": true, "order": 9 },
            "ola": { "who": ["npc:ola"], "player": "Ola?", "text": "4" },
            "rich": { "who": ["FAC_LOBART"], "player": "Mam złoto.", "text": "5", "when": { "gold": 5 } }
            """);
        var story = new FakeStory();
        check("Dialogue: the person's own come first and replace the common ones", Ids(book, story).SequenceEqual(["jan", "farmers"]));
        story.Bag["ITMI_GOLD"] = 5;
        check("Dialogue: requirement", Ids(book, story).SequenceEqual(["jan", "farmers", "rich"]));
        book.Choices(Jan, story)[0].Record(Jan.Key, story);
        check("Dialogue: once said, the common one does not take its place", Ids(book, story).SequenceEqual(["farmers", "rich"]));

        DialogueBook greetings = Book("""
            "cold": { "kind": "Greeting", "text": "Czego?", "when": { "attitude": "cold" } },
            "all": { "kind": "Greeting", "text": "Tak?" },
            "first": { "who": ["npc:jan"], "kind": "Greeting", "text": "Nie znamy się.", "once": true },
            "bye": { "kind": "Farewell", "text": "Bywaj." }
            """);
        SpokenLine first = greetings.Pick(DialogueKind.Greeting, Jan, story)!;
        first.Record(Jan.Key, story);
        check("Dialogue: a greeting said once", first.Id == "first" && greetings.Pick(DialogueKind.Greeting, Jan, story)!.Id == "all");
        story.Attitude = Attitude.Cold;
        check("Dialogue: a greeting for the disliked", greetings.Pick(DialogueKind.Greeting, Jan, story)!.Id == "cold");
        check("Dialogue: a farewell is not a question", greetings.Pick(DialogueKind.Farewell, Jan, story)!.Id == "bye" && Ids(greetings, story).Length == 0);
    }

    private static void Repeating(Action<string, bool> check)
    {
        DialogueBook book = Book("""
            "hourly": { "player": "?", "text": "!", "repeat": { "times": 2, "minutes": 60 } },
            "paid": { "player": "Oto złoto.", "text": "!", "do": { "gold": -5 } },
            "ready": { "player": "Zrobione.", "text": "!", "do": { "finishMission": "m" } }
            """);
        var story = new FakeStory();
        string fact = DialogueMemory.FactOf(Jan.Key, "hourly");
        bool CanSay() => Ids(book, story).Contains("hourly");
        void Say() => book.Choices(Jan, story).First(line => line.Id == "hourly").Record(Jan.Key, story);

        check("Repeat: the first time", CanSay());
        Say();
        check("Repeat: not at once, but to somebody else", !CanSay() && book.Choices(Jan with { Key = "npc:ola" }, story).Any(line => line.Id == "hourly"));
        story.Ages[fact] = TimeSpan.FromMinutes(61);
        check("Repeat: after the break", CanSay());
        Say();
        story.Ages[fact] = TimeSpan.FromDays(9);
        check("Repeat: not over the limit", !CanSay() && story.Facts[fact] == 2);

        SpokenLine Paid() => book.Choices(Jan, story).Single(line => line.Id == "paid");
        check("Price: seen, but too expensive", Paid().State == LineState.TooPoor && Paid().Dialogue.Do.MissingFor(story)["ITMI_GOLD"] == 5);
        story.Bag["ITMI_GOLD"] = 5;
        check("Price: can be paid", Paid().State == LineState.Open);
        check("Mission: a line that cannot work now is hidden", !Ids(book, story).Contains("ready"));
        story.States["m"] = MissionState.Ready;
        check("Mission: the line comes with the finished work", Ids(book, story).Contains("ready"));
    }

    private static void Answers(Action<string, bool> check)
    {
        DialogueBook book = Book("""
            "praca": { "who": ["npc:jan"], "player": "Szukam pracy.", "text": "Jest." },
            "tak": { "after": ["praca", "ile"], "player": "Biorę.", "text": "Dobrze.", "do": { "startMission": "m" } },
            "ile": { "after": ["praca"], "player": "Ile?", "text": "Dziesięć." },
            "oddaj": { "who": ["cook"], "player": "Mam.", "text": "Daj.", "do": { "finishMission": "m" } }
            """);
        var story = new FakeStory();
        check("Answers: not on the main list", Ids(book, story).SequenceEqual(["praca"]));
        check("Answers: after their dialogue", Ids(book, story, "PRACA").SequenceEqual(["tak", "ile"]) && Ids(book, story, "ile").SequenceEqual(["tak"]));
        check("Answers: belong to the same person", book.OwnersOf("tak").SequenceEqual(["npc:jan"]) && book.GiverOf("m") == "npc:jan" && book.ReceiverOf("m") == "cook" && book.GiverOf("x") == "");
    }

    private static void Words(Action<string, bool> check)
    {
        check("Words: names", DialogueText.Fill("{name}, {label}, {place}: {player}", Jan, "Ola") == "Jan, Chłop, Farma: Ola");
        check("Words: the leader", DialogueText.Fill("Idź do: {leader}.", Jan with { Leader = "Lobart" }, "Ola") == "Idź do: Lobart.");
        check("Words: what is left", DialogueText.Fill("Brakuje: {left:rzepa}.", Jan, "Ola", mission => mission + " x3") == "Brakuje: rzepa x3.");
    }

    private static void Memory(Action<string, bool> check)
    {
        var memory = new PlayerMemory();
        memory.Remember(DialogueMemory.FactOf("bau_950_lobart", "praca"), 2, DateTimeOffset.UtcNow);
        memory.Remember(DialogueMemory.FactOf("npc:jan", "praca"), 1, DateTimeOffset.UtcNow);
        memory.Remember("praca", 9, DateTimeOffset.UtcNow);
        int Times(string dialogue, string speaker = "") => DialogueMemory.TimesSaid(memory, dialogue, speaker);
        check("Memory: whom it was said to", Times("bau_950/PRACA") == 2 && Times("npc:jan/praca") == 1 && Times("npc:ola/praca") == 0);
        check("Memory: the speaker and anyone", Times("praca", "npc:jan") == 1 && Times("praca") == 3);
        DialogueMemory.Forget(memory, "praca", "npc:jan");
        check("Memory: forgotten only there", Times("praca", "npc:jan") == 0 && Times("praca") == 2 && memory.Recall("praca") == 9);
    }

    private static void Mistakes(BehaviorContent content, Action<string, bool> check)
    {
        void Refuses(string name, string dialogues, string hint)
        {
            try
            {
                DialogueBook book = Book(dialogues);
                var catalog = new RuleCatalog { Npcs = content.Catalog.Npcs, Items = content.Catalog.Items, Missions = content.Catalog.Missions, Dialogues = book.Dialogues.Keys };
                DialogueCheck.Demand(book, catalog, [.. content.Blocks.Professions.Keys, "FAC_LOBART"]);
                check($"Dialogue refused: {name}", hint.Length == 0);
            }
            catch (Exception error) when (error is JsonException or InvalidDataException)
            {
                check($"Dialogue refused: {name} ({error.Message})", hint.Length > 0 && error.Message.Contains(hint));
            }
        }

        Refuses("correct one passes", """ "a": { "who": ["bau_950_lobart", "FAC_LOBART", "BAU"], "player": "?", "text": "!" } """, "");
        Refuses("unknown person", """ "a": { "who": ["bau_950_lobar"], "player": "?", "text": "!" } """, "bau_950_lobart");
        Refuses("no words of the player", """ "a": { "text": "!" } """, "player");
        Refuses("nothing happens", """ "a": { "player": "?" } """, "nothing happens after it");
        Refuses("a greeting with the player's words", """ "a": { "kind": "Greeting", "player": "?", "text": "!" } """, "only the character");
        Refuses("a greeting that trades", """ "a": { "kind": "Greeting", "text": "!", "do": { "market": "x" } } """, "after the player's words");
        Refuses("after nothing", """ "kowal": { "player": "?", "text": "!" }, "b": { "after": ["kowall"], "player": "?", "text": "!" } """, "kowal");
        Refuses("after itself", """ "a": { "after": ["a"], "player": "?", "text": "!" } """, "after itself");
        Refuses("once and repeat", """ "a": { "player": "?", "text": "!", "once": true, "repeat": { "times": 2 } } """, "same time");
        Refuses("negative numbers", """ "a": { "player": "?", "text": "!", "repeat": { "times": -2 } } """, "negative");
        Refuses("a strange id", """ "a/b": { "player": "?", "text": "!" } """, "letters");
        Refuses("unknown field", """ "a": { "player": "?", "answer": "!" } """, "answer");
        Refuses("unknown dialogue in a requirement", """ "kowal": { "player": "?", "text": "!", "when": { "dialogue": "kowall" } } """, "kowal");
        Refuses("unknown mission in the words", """ "a": { "player": "?", "text": "{left:MIS_LOBART_TURNIP}" } """, "MIS_LOBART_TURNIPS");
        DialogueBook circle = Book(""" "a": { "after": ["b"], "player": "?", "text": "!" }, "b": { "after": ["a"], "player": "?", "text": "!" }, "c": { "player": "?", "text": "!" } """);
        check("Dialogue: two that wait for each other", DialogueCheck.Warnings(circle).Count() == 2);
    }
}
