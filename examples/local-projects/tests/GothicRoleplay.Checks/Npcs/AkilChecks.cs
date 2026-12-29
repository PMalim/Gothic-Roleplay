using GothicOnline;
using GothicRoleplay.Agents;
using GothicRoleplay.Dialogues;
using GothicRoleplay.Generation;
using GothicRoleplay.Items;
using GothicRoleplay.Rules;
using GothicRoleplay.WorldData;

/// <summary>The five missions of Akil's farm played through, each way they can go.</summary>
static class AkilChecks
{
    private const string Guests = "MIS_AKIL_MERCENARIES";
    private const string Brothers = "MIS_AKIL_BROTHERS";
    private const string Debt = "MIS_RANDOLPH_DEBT";
    private const string Parcel = "MIS_AKIL_PARCEL";
    private const string Mushrooms = "MIS_KATI_MUSHROOMS";

    public static void Run(BehaviorContent content, Action<string, bool> check)
    {
        foreach (string way in new[] { "DIA_ENGARDO_GOLD", "DIA_ENGARDO_BEER", "DIA_ENGARDO_THREAT", "DIA_ENGARDO_ONAR" })
        {
            check($"Akil: the mercenaries give in, {way}", GuestsLeave(content, way));
        }

        check("Akil: a dead mercenary ends the mission", DeadGuest(content));
        check("Akil: brothers reconciled with a bottle", BrothersAgree(content, "DIA_EGILL_BOOZE"));
        check("Akil: brothers reconciled by Kati", BrothersAgree(content, "DIA_EGILL_SOUP"));
        check("Akil: Kati gets her mushrooms", SoupIsReady(content));
        check("Akil: Randolph's debt", DebtIsPaid(content));
        check("Akil: the parcel, also a lost one", ParcelArrives(content));
    }

    private sealed class Farm(BehaviorContent content)
    {
        public FakeStory Story { get; } = new();

        /// <summary>Says the lines one after another; false when one of them is not there or too dear.</summary>
        public bool Say(string key, params string[] dialogues)
        {
            Resident resident = content.Khorinis.Find(key)!;
            var speaker = new DialogueSpeaker { Key = key, Name = resident.Name, Profession = resident.Profession, Faction = resident.Faction, Community = resident.Faction };
            string after = "";
            foreach (string dialogue in dialogues)
            {
                IReadOnlyList<SpokenLine> answers = after.Length > 0 ? content.Dialogues.Choices(speaker, Story, after) : [];
                IReadOnlyList<SpokenLine> lines = answers.Any(line => line.State == LineState.Open) ? answers : content.Dialogues.Choices(speaker, Story);
                if (lines.FirstOrDefault(line => line.Id == dialogue && line.State == LineState.Open) is not { } said)
                {
                    return false;
                }

                said.Record(key, Story);
                said.Dialogue.Do.Run(Story);
                after = dialogue;
                Progress();
            }

            return true;
        }

        public bool IsDone(string mission) => Story.States.GetValueOrDefault(mission) == MissionState.Done;

        private void Progress()
        {
            foreach (string id in Story.States.Where(state => state.Value == MissionState.Active).Select(state => state.Key).ToList())
            {
                var mission = content.Missions.Find(id)!;
                if (mission.Tasks.Keys.All(task => Story.TimesSaid(task) > 0) && mission.Needs.All(need => Story.AmountOf(need.Key) >= need.Value))
                {
                    Story.States[id] = MissionState.Ready;
                }
            }
        }
    }

    private static bool GuestsLeave(BehaviorContent content, string way)
    {
        var farm = new Farm(content);
        bool isTaken = !farm.Say("sld_841_engardo", "DIA_ENGARDO_BUSINESS") && farm.Say("bau_940_akil", "DIA_AKIL_TROUBLE", "DIA_AKIL_TROUBLE_GUARD", "DIA_AKIL_TROUBLE_YES");
        bool needsMeans = !farm.Say("sld_841_engardo", "DIA_ENGARDO_BUSINESS", way);
        farm.Story.Bag["ITMI_GOLD"] = 50;
        farm.Story.Bag["ITFO_BEER"] = 3;
        farm.Story.Stats[PlayerAttribute.Strength] = 50;
        farm.Story.Reputations["FAC_ONAR"] = 15;
        return isTaken && needsMeans
            && farm.Say("sld_840_alvares", "DIA_ALVARES_ADVICE")
            && farm.Say("sld_841_engardo", "DIA_ENGARDO_BUSINESS", way, "DIA_ENGARDO_CONSENT")
            && !farm.Say("sld_841_engardo", "DIA_ENGARDO_BUSINESS")
            && farm.Say("bau_940_akil", "DIA_AKIL_MERCENARIES_DELIVER")
            && farm.IsDone(Guests);
    }

    private static bool DeadGuest(BehaviorContent content)
    {
        var farm = new Farm(content);
        bool isTaken = farm.Say("bau_940_akil", "DIA_AKIL_TROUBLE", "DIA_AKIL_TROUBLE_YES");
        farm.Story.Dead.Add("sld_841_engardo");
        return isTaken && farm.Say("bau_940_akil", "DIA_AKIL_MERCENARIES_DEAD") && !farm.Story.States.ContainsKey(Guests) && !farm.Say("bau_940_akil", "DIA_AKIL_TROUBLE");
    }

    private static bool BrothersAgree(BehaviorContent content, string way)
    {
        var farm = new Farm(content);
        farm.Story.States[Mushrooms] = MissionState.Done;
        bool isTaken = farm.Say("bau_944_ehnim", "DIA_EHNIM_BROTHER", "DIA_EHNIM_BROTHER_YES") && farm.Say("bau_945_egill", "DIA_EGILL_GRUDGE", "DIA_EGILL_LIE");
        bool needsMeans = !farm.Say("bau_945_egill", way);
        farm.Story.Bag["ITFO_BOOZE"] = 1;
        return isTaken && needsMeans
            && farm.Say("bau_941_kati", "DIA_KATI_BROTHERS")
            && farm.Say("bau_945_egill", way, "DIA_EGILL_CONSENT")
            && farm.Say("bau_944_ehnim", "DIA_EHNIM_BROTHERS_DELIVER")
            && farm.IsDone(Brothers);
    }

    private static bool SoupIsReady(BehaviorContent content)
    {
        var farm = new Farm(content);
        bool isTaken = farm.Say("bau_941_kati", "DIA_KATI_HELP", "DIA_KATI_HELP_YES", "DIA_KATI_MUSHROOMS_MISSING");
        farm.Story.Bag["ITPL_MUSHROOM_01"] = 5;
        farm.Story.States[Mushrooms] = MissionState.Ready;
        return isTaken && farm.Say("bau_941_kati", "DIA_KATI_MUSHROOMS_DELIVER") && farm.IsDone(Mushrooms);
    }

    private static bool DebtIsPaid(BehaviorContent content)
    {
        var farm = new Farm(content);
        bool isTaken = farm.Say("bau_942_randolph", "DIA_RANDOLPH_DEBT", "DIA_RANDOLPH_DEBT_CERTAIN", "DIA_RANDOLPH_DEBT_YES");
        bool needsGold = !farm.Say("bau_970_orlan", "DIA_ORLAN_DEBT");
        farm.Story.Bag["ITMI_GOLD"] = 30;
        return isTaken && needsGold && farm.Say("bau_970_orlan", "DIA_ORLAN_DEBT") && farm.Story.AmountOf("ITMI_GOLD") == 0
            && farm.Say("bau_942_randolph", "DIA_RANDOLPH_DEBT_DELIVER") && farm.IsDone(Debt);
    }

    private static bool ParcelArrives(BehaviorContent content)
    {
        var farm = new Farm(content);
        bool waits = !farm.Say("bau_940_akil", "DIA_AKIL_PARCEL");
        farm.Story.States[Guests] = MissionState.Done;
        bool isTaken = farm.Say("bau_940_akil", "DIA_AKIL_PARCEL", "DIA_AKIL_PARCEL_WAY", "DIA_AKIL_PARCEL_YES") && farm.Story.AmountOf("ITMI_BALTRAMPAKET") == 1;

        farm.Story.AbandonMission(Parcel);
        bool isGivenOnce = farm.Say("bau_940_akil", "DIA_AKIL_PARCEL", "DIA_AKIL_PARCEL_YES_AGAIN") && farm.Story.AmountOf("ITMI_BALTRAMPAKET") == 1;

        farm.Story.Bag["ITMI_BALTRAMPAKET"] = 0;
        farm.Story.Bag["ITMI_GOLD"] = 50;
        bool isReplaced = !farm.Say("vlk_410_baltram", "DIA_BALTRAM_PARCEL") && farm.Say("bau_940_akil", "DIA_AKIL_PARCEL_LOST");
        return waits && isTaken && isGivenOnce && isReplaced
            && farm.Say("vlk_410_baltram", "DIA_BALTRAM_PARCEL") && farm.Story.AmountOf("ITMI_BALTRAMPAKET") == 0
            && farm.Say("bau_940_akil", "DIA_AKIL_PARCEL_DELIVER") && farm.IsDone(Parcel);
    }
}
