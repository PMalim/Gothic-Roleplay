namespace GothicRoleplay.Rules.Requirements;

/// <summary>Requirements: the time of day, the activity of the speaker and chance.</summary>
internal static class WorldRequirements
{
    public static IReadOnlyList<RuleKind<RequirementRule>> All { get; } =
    [
        new("hours", RuleShape.Hours, "the hour in the game is within this range (it may pass midnight)", """["20:00", "06:00"]""", value =>
        {
            IReadOnlyList<string> hours = RuleJson.Names(value);
            if (hours.Count != 2)
            {
                throw RuleJson.Wrong(value, Tr("[\"from\", \"to\"]"));
            }

            int from = Schedule.ParseMinutes(hours[0]) % 1440;
            int to = Schedule.ParseMinutes(hours[1]) % 1440;
            return new RequirementRule(story => Schedule.InRange(story.Minute, from, to));
        }),
        new("uses", RuleShape.Names, "the speaker now uses, following the routine, one of these: an object, an item or a pose", """["STOVE", "ITMI_RAKE"]""", value =>
        {
            IReadOnlyList<string> things = RuleJson.Names(value);
            return new RequirementRule(story => things.Contains(story.Activity, StringComparer.OrdinalIgnoreCase));
        }),
        new("area", RuleShape.Names, "the player stands in one of these areas (areas.json)", "\"AREA_LOBART_FIELD_01\"", value =>
        {
            IReadOnlyList<string> areas = RuleJson.Names(value);
            return new RequirementRule(story => areas.Any(story.IsIn), catalog => RuleCatalog.Demand(areas, catalog.Areas, Tr("area")));
        }),
        new("beasts", RuleShape.Names, "beasts of one of these visits have come and are still alive (areas.json, beasts)", "\"VISIT_LOBART_WOLVES\"", value =>
        {
            IReadOnlyList<string> visits = RuleJson.Names(value);
            return new RequirementRule(story => visits.Any(story.AreBeastsHere), catalog => RuleCatalog.Demand(visits, catalog.Visits, Tr("visit of beasts")));
        }),
        new("bounty", RuleShape.Names, "has killed beasts of one of these visits and has not been paid for them yet", "\"VISIT_LOBART_WOLVES\"", value =>
        {
            IReadOnlyList<string> visits = RuleJson.Names(value);
            return new RequirementRule(story => visits.Any(visit => story.BountiesOf(visit) > 0), catalog => RuleCatalog.Demand(visits, catalog.Visits, Tr("visit of beasts")));
        }),
        new("chance", RuleShape.Fraction, "chance from 0 to 1; drawn every time it is shown", "0.3", value =>
        {
            double chance = RuleJson.Fraction(value);
            return new RequirementRule(story => story.Roll() < chance);
        }),
    ];
}
