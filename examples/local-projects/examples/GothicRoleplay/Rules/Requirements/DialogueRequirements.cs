namespace GothicRoleplay.Rules.Requirements;

/// <summary>
/// Requirements: which dialogues the player has held. The id is enough. A dialogue shared by many characters counts with the
/// speaker, and "character/id" points at somebody else.
/// </summary>
internal static class DialogueRequirements
{
    public static IReadOnlyList<RuleKind<RequirementRule>> All { get; } =
    [
        new("dialogue", RuleShape.Names, "has held all these dialogues", "\"DIA_MIRKA_HELP\"", value =>
        {
            IReadOnlyList<string> dialogues = RuleJson.Names(value);
            return new RequirementRule(
                story => dialogues.All(dialogue => story.TimesSaid(dialogue) > 0),
                catalog => catalog.DemandDialogues(dialogues));
        }),
        new("noDialogue", RuleShape.Names, "has held none of these dialogues", "\"DIA_MIRKA_HELP\"", value =>
        {
            IReadOnlyList<string> dialogues = RuleJson.Names(value);
            return new RequirementRule(
                story => dialogues.All(dialogue => story.TimesSaid(dialogue) == 0),
                catalog => catalog.DemandDialogues(dialogues));
        }),
        new("dialogueCount", RuleShape.Ranges, "has held this dialogue so many times", """{ "DIA_MIRKA_BANDAGE": 3 }""", value =>
        {
            IReadOnlyDictionary<string, ValueRange> ranges = RuleJson.Ranges(value);
            return ranges.ContainsKey("")
                ? throw RuleJson.Wrong(value, Tr("{ \"dialogue-id\": number }"))
                : new RequirementRule(
                    story => ranges.All(range => range.Value.Contains(story.TimesSaid(range.Key))),
                    catalog => catalog.DemandDialogues(ranges.Keys));
        }),
    ];
}
