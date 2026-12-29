namespace GothicRoleplay.Rules.Actions;

/// <summary>Actions: missions and the memory about a player.</summary>
internal static class MissionActions
{
    public static IReadOnlyList<RuleKind<ActionRule>> All { get; } =
    [
        Mission("startMission", "starts a mission", (story, mission) => story.StartMission(mission), MissionState.None, (story, mission) => story.CanStart(mission)),
        Mission("finishMission", "hands a mission in: takes what is needed and gives the reward", (story, mission) => story.FinishMission(mission), MissionState.Ready, (story, mission) => story.StateOf(mission) == MissionState.Ready),
        Mission("abandonMission", "breaks a mission off without a penalty", (story, mission) => story.AbandonMission(mission), null),
        new("remember", RuleShape.Names, "remembers a fact about the player (for good, in the database)", "\"FACT_KNOWS_PASSWORD\"", value =>
        {
            IReadOnlyList<string> facts = RuleJson.Names(value);
            return new ActionRule(story =>
            {
                foreach (string fact in facts)
                {
                    story.Remember(fact, 1);
                }
            });
        }),
        new("forget", RuleShape.Names, "forgets a fact or a counter", "\"FACT_KNOWS_PASSWORD\"", value =>
        {
            IReadOnlyList<string> facts = RuleJson.Names(value);
            return new ActionRule(story =>
            {
                foreach (string fact in facts)
                {
                    story.Forget(fact);
                }
            });
        }),
        new("forgetDialogue", RuleShape.Names, "as if the dialogue had never been held: a single one can be held again", "\"DIA_MIRKA_BANDAGE\"", value =>
        {
            IReadOnlyList<string> dialogues = RuleJson.Names(value);
            return new ActionRule(story =>
            {
                foreach (string dialogue in dialogues)
                {
                    story.ForgetDialogue(dialogue);
                }
            })
            {
                Check = catalog => catalog.DemandDialogues(dialogues),
            };
        }),
        new("count", RuleShape.Amounts, "changes a counter by this much", """{ "FACT_BEERS_FOR_VINO": 1 }""", value =>
        {
            IReadOnlyDictionary<string, int> counters = RuleJson.Amounts(value);
            return new ActionRule(story =>
            {
                foreach ((string counter, int change) in counters)
                {
                    story.Remember(counter, story.Recall(counter) + change);
                }
            });
        }),
    ];

    private static RuleKind<ActionRule> Mission(string name, string help, Action<IStory, string> act, MissionState? needed, Func<IStoryView, string, bool>? canRun = null) =>
        new(name, RuleShape.Text, help, "\"MIS_LOBART_TURNIPS\"", value =>
        {
            string mission = RuleJson.Text(value);
            return new ActionRule(story => act(story, mission))
            {
                Check = catalog => RuleCatalog.Demand([mission], catalog.Missions, Tr("mission")),
                Starts = needed == MissionState.None ? mission : "",
                Finishes = needed == MissionState.Ready ? mission : "",
                CanRun = canRun is null ? null : story => canRun(story, mission),
            };
        });
}
