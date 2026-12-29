using GothicRoleplay.Agents;
using GothicRoleplay.Dialogues;
using GothicRoleplay.Generation;
using GothicRoleplay.Rules;
using GothicRoleplay.WorldData;

/// <summary>The shipped content played through: Lobart's farm from the first word to the last mission, and everybody on the island.</summary>
static class FarmChecks
{
    private const string Turnips = "MIS_LOBART_TURNIPS";
    private const string Soup = "MIS_HILDA_TURNIPS";
    private const string Ointment = "MIS_MIRKA_HERBS";

    public static void Run(BehaviorContent content, Action<string, bool> check)
    {
        check($"Content: no warnings {string.Join(" ", content.Warnings)}", content.Warnings.Count == 0);
        Lobart(content, check);
        Mirka(content, check);
        Everybody(content, check);
        Fines(content, check);
    }

    /// <summary>Every community with law has a leader, and only the leader takes the gold.</summary>
    private static void Fines(BehaviorContent content, Action<string, bool> check)
    {
        foreach ((string id, var community) in content.Settings.Communities.Where(place => content.Life.Rules.Crime.Kinds.Contains(place.Value.Kind)))
        {
            Resident? leader = content.Khorinis.Find(community.Leader);
            check($"Fines: {id} has a leader who stands in the world", leader is { IsPlaced: true });
            foreach (Resident resident in content.Khorinis.Residents.Where(resident => !resident.IsBeast && community.Factions.Contains(resident.Faction)))
            {
                bool isLeader = resident == leader;
                var story = new FakeStory { IsLeader = isLeader, Fines = { [""] = 10, [id] = 10 }, Bag = { ["ITMI_GOLD"] = 15 } };
                var speaker = new DialogueSpeaker { Key = resident.Key, Profession = resident.Profession, Faction = resident.Faction, Community = id };
                var talk = new Talk(content, speaker, story);
                SpokenLine[] payments = [.. talk.Lines().Where(line => line.Id == "DIA_LEADER_FINE")];
                bool isRight = isLeader
                    ? payments.Length == 1 && !talk.Has("Komu mam zapłacić grzywnę?")
                    : payments.Length == 0 && talk.Has("Komu mam zapłacić grzywnę?");
                if (!isRight)
                {
                    check($"Fines: {resident.Key} in {id}", false);
                }

                if (isLeader)
                {
                    var poor = new FakeStory { IsLeader = true, Fines = { [""] = 10 } };
                    check($"Fines: {resident.Key} refuses too little gold", content.Dialogues.Choices(speaker, poor).Single(line => line.Dialogue.Player == "Zapłacę grzywnę.").Id == "DIA_LEADER_FINE_POOR");
                    talk.Say("Zapłacę grzywnę.");
                    check($"Fines: {resident.Key} takes the gold", story.AmountOf("ITMI_GOLD") == 5 && story.FineIn("") == 0);
                }
            }
        }
    }

    private static DialogueSpeaker Speaker(string key, string profession) => new() { Key = key, Profession = profession, Faction = "FAC_LOBART", Community = "FAC_LOBART", Name = "Ktoś" };

    /// <summary>One player and one person: the way the server leads the talk.</summary>
    private sealed class Talk(BehaviorContent content, DialogueSpeaker speaker, FakeStory story)
    {
        private string after = "";

        public string Greeting()
        {
            SpokenLine line = content.Dialogues.Pick(DialogueKind.Greeting, speaker, story)!;
            line.Record(speaker.Key, story);
            line.Dialogue.Do.Run(story);
            after = "";
            return line.Id;
        }

        public IReadOnlyList<SpokenLine> Lines()
        {
            IReadOnlyList<SpokenLine> answers = after.Length > 0 ? content.Dialogues.Choices(speaker, story, after) : [];
            return answers.Any(line => line.State == LineState.Open) ? answers : content.Dialogues.Choices(speaker, story);
        }

        public bool Has(string words) => Lines().Any(line => line.Dialogue.Player == words && line.State == LineState.Open);

        public void Say(string words)
        {
            SpokenLine line = Lines().First(line => line.Dialogue.Player == words && line.State == LineState.Open);
            line.Record(speaker.Key, story);
            line.Dialogue.Do.Run(story);
            after = line.Id;
        }
    }

    private static void Lobart(BehaviorContent content, Action<string, bool> check)
    {
        var story = new FakeStory();
        var lobart = new Talk(content, Speaker("bau_950_lobart", "BAU"), story);
        var hilda = new Talk(content, Speaker("bau_951_hilda", "BAU"), story);
        var vino = new Talk(content, Speaker("bau_952_vino", "BAU"), story);

        check("Farm: Lobart meets a stranger once", lobart.Greeting() == "DIA_LOBART_HELLO_FIRST" && lobart.Greeting() == "DIA_LOBART_HELLO");
        check("Farm: more to ask after the name", !lobart.Has("Kto tu jeszcze pracuje?"));
        lobart.Say("Kim jesteś?");
        check("Farm: the name is asked once", !lobart.Has("Kim jesteś?") && lobart.Has("Kto tu jeszcze pracuje?") && vino.Has("Kim jesteś?"));
        lobart.Say("Kto tu jeszcze pracuje?");
        check("Farm: and the rest too", !lobart.Has("Kto tu jeszcze pracuje?"));
        lobart.Say("Opowiedz mi o tym miejscu.");
        check("Farm: nobody tells about the farm twice", !lobart.Has("Opowiedz mi o tym miejscu.") && !vino.Has("Opowiedz mi o tym miejscu."));
        check("Farm: the others send to Lobart", vino.Has("Szukam roboty."));

        lobart.Say("Szukam roboty.");
        check("Farm: the offer has its own answers", lobart.Lines().Select(line => line.Id).SequenceEqual(["DIA_LOBART_WORK_PAY", "DIA_LOBART_WORK_YES", "DIA_LOBART_WORK_NO"]));
        lobart.Say("Co z tego będę miał?");
        lobart.Say("Grzebanie w ziemi to nie dla mnie.");
        check("Farm: a refused work waits", lobart.Has("Szukam roboty."));
        lobart.Say("Szukam roboty.");
        lobart.Say("Dobra, zbiorę tę rzepę.");
        check("Farm: a taken work is not offered", story.States[Turnips] == MissionState.Active && !lobart.Has("Szukam roboty.") && !vino.Has("Szukam roboty.") && lobart.Has("Co z tą rzepą?"));
        check("Farm: Lobart remembers", lobart.Greeting() == "DIA_LOBART_HELLO_RUNNING");
        story.States[Turnips] = MissionState.Ready;
        lobart.Say("Przyniosłem twoją rzepę.");
        check("Farm: turnips are done", story.States[Turnips] == MissionState.Done && vino.Greeting() == "DIA_VINO_HELLO_FIRST" && lobart.Greeting() == "DIA_LOBART_HELLO_AFTER");

        lobart.Say("Masz dla mnie coś jeszcze?");
        lobart.Say("Zaniosę.");
        check("Farm: turnips for Hilda", story.Bag["ITPL_BEET"] == 5 && hilda.Has("Miałem ci przynieść rzepę.") && !hilda.Has("Jestem głodny."));
        story.States[Soup] = MissionState.Ready;
        hilda.Say("Lobart przysyła rzepę.");
        hilda.Say("Jestem głodny.");
        check("Farm: Hilda feeds a helper, but not all day", story.Bag["ITFO_STEW"] == 1 && !hilda.Has("Jestem głodny."));

        SpokenLine Trade() => lobart.Lines().Single(line => line.Dialogue.Player == "Pokaż mi swoje towary.");
        check("Farm: trade with a helper", Trade().Id == "DIA_MARKET_LOBART" && hilda.Has("Pokaż mi swoje towary."));
        hilda.Say("Pokaż mi swoje towary.");
        check("Farm: Hilda opens her own market", story.Calls.Last() == "market MARKET_HILDA");
        story.States[Turnips] = MissionState.None;
        check("Farm: no trade with a stranger", Trade().Id == "DIA_LOBART_NO_WARES");
        story.Scores[""] = 15;
        check("Farm: trade with somebody they like", Trade().Id == "DIA_MARKET_LOBART");
        story.Scores.Clear();
        story.Attitude = Attitude.Cold;
        story.States.Clear();
        check("Farm: no work for the disliked, but a way back", !lobart.Has("Szukam roboty.") && lobart.Greeting() == "DIA_HELLO_DISLIKE" && lobart.Lines().Any(line => line.Id == "DIA_LOBART_CONSENT" && line.State == LineState.TooPoor));
    }

    private static void Mirka(BehaviorContent content, Action<string, bool> check)
    {
        var story = new FakeStory();
        var mirka = new Talk(content, Speaker("npc:bau_5001_mirka", "BAU"), story);
        var hilda = new Talk(content, Speaker("bau_951_hilda", "BAU"), story);
        check("Mirka: introduces herself once", mirka.Greeting() == "DIA_MIRKA_HELLO_FIRST" && mirka.Greeting() == "DIA_MIRKA_HELLO");
        check("Mirka: Hilda gives the pot only when asked for", !hilda.Has("Mirka prosi o swój garnek."));
        mirka.Say("Mogę ci w czymś pomóc?");
        mirka.Say("Pomogę.");
        check("Mirka: mission taken", mirka.Has("Czego jeszcze brakuje?") && !mirka.Has("Mogę ci w czymś pomóc?"));
        hilda.Say("Mirka prosi o swój garnek.");
        check("Mirka: the pot is a task of the mission", content.Missions.Find(Ointment)!.Tasks.Keys.All(task => story.TimesSaid(task) == 1) && !hilda.Has("Mirka prosi o swój garnek."));
        story.States[Ointment] = MissionState.Ready;
        mirka.Say("Mam zioła i garnek od Hildy.");
        mirka.Say("Nauczysz mnie warzyć mikstury?");
        check("Mirka: teaches after the mission, for gold", mirka.Lines().Any(line => line.Dialogue.Player == "Oto złoto." && line.State == LineState.TooPoor));
        story.Recipes.Add("RECIPE_HEALING_01");
        mirka.Say("Muszę to przemyśleć.");
        check("Mirka: teaches once", !mirka.Has("Nauczysz mnie warzyć mikstury?"));
    }

    private static void Everybody(BehaviorContent content, Action<string, bool> check)
    {
        string CommunityOf(string faction) => content.Settings.Communities.FirstOrDefault(place => place.Value.Factions.Contains(faction)).Key ?? "";
        HashSet<string> sellers = [.. content.Dialogues.Dialogues.Values.Where(dialogue => content.Markets.Markets.Keys.Any(dialogue.Do.Opens)).SelectMany(dialogue => dialogue.Who)];
        check($"Everybody talks: every market has a seller {sellers.Count}", sellers.All(seller => content.Khorinis.Find(seller) is not null));
        foreach (Resident resident in content.Khorinis.Residents.Where(resident => !resident.IsBeast && resident.IsPlaced))
        {
            var speaker = new DialogueSpeaker { Key = resident.Key, Name = resident.Name, Label = resident.Label, Profession = resident.Profession, Faction = resident.Faction, Community = CommunityOf(resident.Faction), Place = "Tu" };
            foreach (Attitude attitude in new[] { Attitude.Friend, Attitude.Neutral, Attitude.Cold })
            {
                var story = new FakeStory { Attitude = attitude };
                string[] asked = [.. content.Dialogues.Choices(speaker, story).Select(line => line.Dialogue.Player)];
                SpokenLine? greeting = content.Dialogues.Pick(DialogueKind.Greeting, speaker, story);
                SpokenLine? farewell = content.Dialogues.Pick(DialogueKind.Farewell, speaker, story);
                bool isComplete = greeting is not null && farewell is not null
                    && new[] { "Kim jesteś?", "Opowiedz mi o tym miejscu.", "Co o mnie myślicie?" }.All(asked.Contains)
                    && asked.Contains("Pokaż mi swoje towary.") == sellers.Contains(resident.Key);
                if (!isComplete)
                {
                    check($"Everybody talks: {resident.Key} {attitude}: {string.Join(", ", asked)}", false);
                }
            }
        }

        string[] unfilled = [.. content.Dialogues.Dialogues.SelectMany(entry => entry.Value.Text.All.Append(entry.Value.Player))
            .Where(text => DialogueText.Fill(text, Speaker("x", "x"), "Jan", _ => "").Contains('{'))];
        check($"Everybody talks: no unknown marks {string.Join(" ", unfilled)}", unfilled.Length == 0);
    }
}
