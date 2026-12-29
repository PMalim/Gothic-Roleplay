using GothicRoleplay.WorldData;
using GothicRoleplay.Rules;
using GothicOnline;
using GothicRoleplay.Dialogues;
using GothicRoleplay.Generation;
using GothicRoleplay.Missions;
using GothicRoleplay.Players;
using GothicRoleplay.Relations;

/// <summary>The talks of the city led like a player leads them: the guard, the masters, the thieves and pockets.</summary>
internal static class CityStoryChecks
{
    public static void Run(BehaviorContent content, Action<bool, string> check)
    {
        Gate(content, check);
        Guard(content, check);
        Masters(content, check);
        Thieves(content, check);
        Pockets(content, check);
    }

    private sealed class Talk(BehaviorContent content, string key, FakeStory story)
    {
        private readonly DialogueSpeaker speaker = SpeakerOf(content, key);
        private string after = "";

        private static DialogueSpeaker SpeakerOf(BehaviorContent content, string key)
        {
            Resident resident = content.Khorinis.Find(key)!;
            string community = content.Settings.Communities.First(place => place.Value.Factions.Contains(resident.Faction) || place.Key == resident.Faction).Key;
            return new DialogueSpeaker { Key = key, Profession = resident.Profession, Faction = resident.Faction, Community = community };
        }

        private SpokenLine? Find(string words)
        {
            IReadOnlyList<SpokenLine> answers = after.Length > 0 ? content.Dialogues.Choices(speaker, story, after) : [];
            return answers.Concat(content.Dialogues.Choices(speaker, story)).FirstOrDefault(line => line.Dialogue.Player == words && line.State == LineState.Open);
        }

        public bool Has(string words) => Find(words) is not null;

        public string? Say(string words)
        {
            if (Find(words) is not { } line)
            {
                return null;
            }

            line.Record(key, story);
            line.Dialogue.Do.Run(story);
            after = line.Id;
            return line.Id;
        }

        /// <summary>Takes a mission and brings it back.</summary>
        public bool Do(string mission, string ask, string yes, string done)
        {
            bool isTaken = Say(ask) is not null && Say(yes) is not null && story.StateOf(mission) == MissionState.Active && !Has(ask);
            story.States[mission] = MissionState.Ready;
            return isTaken && Say(done) is not null && story.StateOf(mission) == MissionState.Done;
        }
    }

    private static void Gate(BehaviorContent content, Action<bool, string> check)
    {
        var story = new FakeStory { Bag = { ["ITMI_GOLD"] = 100 } };
        var guard = new Talk(content, "mil_309_stadtwache", story);
        check(guard.Say("Dlaczego nie mogę wejść?") is not null && guard.Has("Skąd wziąć przepustkę?"), "gate talk: the guard explains");
        check(guard.Say("Oto sto sztuk złota na koszty pisarza.") is not null && !guard.Has("Dlaczego nie mogę wejść?"), "gate talk: a pass is bought once");
        check(!new Talk(content, "mil_309_stadtwache", new FakeStory { Guild = "GIL_MIL" }).Has("Dlaczego nie mogę wejść?"), "gate talk: a guard does not ask");
    }

    private static void Guard(BehaviorContent content, Action<bool, string> check)
    {
        const string join = "Chcę wstąpić do straży miejskiej.";
        var story = new FakeStory();
        var andre = new Talk(content, "mil_311_andre", story);
        check(!andre.Has(join), "guard: nobody joins from the street");
        check(andre.Do("MIS_ANDRE_RATS", "Potrzebujesz ludzi do pracy?", "Zajmę się szczurami.", "W kanałach jest już spokojniej."), "guard: rats");

        andre.Say("Masz dla mnie kolejne zadanie?");
        andre.Say("Porozmawiam z Rengaru.");
        var jora = new Talk(content, "vlk_408_jora", story);
        check(!jora.Has("To chyba twoja sakiewka."), "guard: the purse has to be found first");
        check(new Talk(content, "vlk_492_rengaru", story).Say("Oddaj sakiewkę Jory albo idziesz ze mną do koszar.") is not null && jora.Say("To chyba twoja sakiewka.") is not null, "guard: the purse goes back");
        story.States["MIS_ANDRE_PURSE"] = MissionState.Ready;
        andre.Say("Jora ma swoją sakiewkę.");
        check(andre.Do("MIS_ANDRE_ROAD", "Co jeszcze jest do zrobienia?", "Trakt będzie wolny.", "Gobliny nie będą już napadać na chłopów."), "guard: goblins");

        story.Fines[""] = 5;
        check(andre.Say(join) == "DIA_ANDRE_JOIN_CRIMINAL" && !andre.Has("Wchodzę."), "guard: not with a fine");
        story.Fines.Clear();
        check(andre.Say(join) == "DIA_ANDRE_JOIN" && andre.Say("Wchodzę.") is not null && story.Guild == "GIL_MIL" && story.AmountOf("ITAR_MIL_L") == 1, "guard: joined, with armor");
        check(!andre.Has(join), "guard: joined once");

        check(andre.Say("Jaki obchód mam dzisiaj zrobić?") is not null && andre.Say("Wezmę port.") is not null && story.IsOnPatrol, "guard: a round");
        check(!andre.Has("Jaki obchód mam dzisiaj zrobić?"), "guard: one round at a time");
        story.Wages[""] = 50;
        check(andre.Say("Przyszedłem po żołd.") is not null && story.Wages.Count == 0, "guard: pay");
        story.Facts["patrol:PATROL_CITY"] = 5;
        story.Facts["patrol:PATROL_HARBOUR"] = 5;
        check(!andre.Has("Mam już za sobą sporo obchodów."), "guard: a better armor takes time");
        story.Facts["patrol:PATROL_ROAD"] = 3;
        check(andre.Say("Mam już za sobą sporo obchodów.") is not null && story.AmountOf("ITAR_MIL_M") == 1 && !andre.Has("Mam już za sobą sporo obchodów."), "guard: a better armor");

        andre.Say("Chcę odejść ze straży.");
        andre.Say("Na pewno.");
        check(story.Guild == "GIL_NONE" && andre.Say(join) is not null && !andre.Has("Wchodzę.") && andre.Say("Wracam na służbę.") is not null && story.AmountOf("ITAR_MIL_L") == 1, "guard: back without a second armor");
    }

    private static void Masters(BehaviorContent content, Action<bool, string> check)
    {
        const string ask = "Przyjmiesz mnie na czeladnika?";
        (string Npc, string Mission, string Yes, string Done, string Fact, string Lesson)[] masters =
        [
            ("vlk_412_harad", "MIS_HARAD_TEST", "Przyniosę węgiel.", "Pięć brył węgla, tak jak chciałeś.", "FACT_APPRENTICE_HARAD", "Naucz mnie: krótki miecz. (3 punktów nauki, 60 sztuk złota)"),
            ("vlk_413_bosper", "MIS_BOSPER_TEST", "Przyniosę skóry.", "Trzy wilcze skóry.", "FACT_APPRENTICE_BOSPER", "Naucz mnie: krótki łuk. (3 punktów nauki, 60 sztuk złota)"),
            ("vlk_417_constantino", "MIS_CONSTANTINO_TEST", "Znajdę te zioła.", "Zioła, o które prosiłeś.", "FACT_APPRENTICE_CONSTANTINO", "Naucz mnie: esencja many. (3 punktów nauki, 60 sztuk złota)"),
        ];
        foreach (var master in masters)
        {
            var story = new FakeStory();
            var talk = new Talk(content, master.Npc, story);
            check(!talk.Has(master.Lesson), $"{master.Npc}: teaches only apprentices");
            check(talk.Do(master.Mission, ask, master.Yes, master.Done) && story.Recall(master.Fact) == 1 && !talk.Has(ask), $"{master.Npc}: takes an apprentice");
            check(!talk.Has(master.Lesson), $"{master.Npc}: does not teach for nothing");
            story.Points = 3;
            story.Bag["ITMI_GOLD"] = 60;
            check(talk.Say(master.Lesson) is not null && story.Points == 0 && story.AmountOf("ITMI_GOLD") == 0, $"{master.Npc}: teaches");
            foreach (var other in masters.Where(other => other.Npc != master.Npc))
            {
                var elsewhere = new Talk(content, other.Npc, story);
                elsewhere.Say(ask);
                check(!elsewhere.Has(other.Yes), $"{other.Npc}: takes nobody from {master.Npc}");
            }

            talk.Say("Chcę odejść z nauki.");
            check(story.Recall(master.Fact) == 0 && new Talk(content, masters.First(other => other.Npc != master.Npc).Npc, story).Has(ask), $"{master.Npc}: lets an apprentice go");
        }
    }

    private static void Thieves(BehaviorContent content, Action<bool, string> check)
    {
        const string wares = "Pokaż mi swoje towary.";
        var story = new FakeStory { Minute = 1320 };
        var nagur = new Talk(content, "vlk_493_nagur", story);
        var cassia = new Talk(content, "vlk_447_cassia", story);
        nagur.Say(wares);
        check(!story.Calls.Contains("market MARKET_FENCE"), "thieves: the fence does not know a stranger");
        check(!cassia.Has("Przysyła mnie Nagur. Chcę do was dołączyć."), "thieves: Nagur first");
        nagur.Say("Szukam zarobku. Bez pytań.");
        check(cassia.Do("MIS_CASSIA_SILVER", "Przysyła mnie Nagur. Chcę do was dołączyć.", "Dostaniesz swoje srebro.", "Oto srebro.") && story.Guild == "GIL_THIEVES", "thieves: joined");
        nagur.Say(wares);
        check(story.Calls.Contains("market MARKET_FENCE"), "thieves: the fence trades at night");
        story.Minute = 720;
        story.Calls.Clear();
        nagur.Say(wares);
        check(story.Calls.Count == 0, "thieves: and not by day");
        story.Points = 5;
        check(new Talk(content, "vlk_446_jesper", story).Say("Naucz mnie kraść z kieszeni. (5 punktów nauki)") is not null && story.Recall("SKILL_PICKPOCKET") == 1, "thieves: Jesper teaches");

        var guard = new FakeStory { Guild = "GIL_MIL", Minute = 1320, Facts = { ["FACT_KNOWS_GUILD"] = 1 } };
        new Talk(content, "vlk_493_nagur", guard).Say(wares);
        check(!guard.Calls.Contains("market MARKET_FENCE") && !new Talk(content, "vlk_447_cassia", guard).Has("Przysyła mnie Nagur. Chcę do was dołączyć."), "thieves: they avoid the guard");
    }

    private static void Pockets(BehaviorContent content, Action<bool, string> check)
    {
        foreach (string victim in content.Life.Pockets.Keys)
        {
            foreach ((int chance, string words) in new[] { (20, "mała szansa"), (55, "spora szansa"), (90, "prawie na pewno") })
            {
                var story = new FakeStory { PocketChance = chance, Facts = { ["SKILL_PICKPOCKET"] = 1 } };
                var talk = new Talk(content, victim, story);
                bool isRight = talk.Say($"(Sięgnij do kieszeni: {words})") is not null && story.Calls.Contains("pickpocket");
                check(isRight, $"pocket: {victim} at {chance}%");
            }

            check(!new Talk(content, victim, new FakeStory { PocketChance = 55 }).Has("(Sięgnij do kieszeni: spora szansa)"), $"pocket: {victim} is safe from the untaught");
        }
    }
}
