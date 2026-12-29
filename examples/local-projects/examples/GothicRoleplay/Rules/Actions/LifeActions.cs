namespace GothicRoleplay.Rules.Actions;

/// <summary>Actions: experience, pay, punishment, healing and property (life.json).</summary>
internal static class LifeActions
{
    public static IReadOnlyList<RuleKind<ActionRule>> All { get; } =
    [
        new("experience", RuleShape.Number, "gives experience", "50", value =>
        {
            int amount = RuleJson.Number(value);
            return new ActionRule(story => story.Earn(amount));
        }),
        new("points", RuleShape.Number, "gives learning points, and a negative number takes them; without enough points the line is not shown", "-5", value =>
        {
            int amount = RuleJson.Number(value);
            return new ActionRule(story => story.ChangePoints(amount)) { CanRun = story => story.Points + amount >= 0 };
        }),
        new("payWage", RuleShape.Flag, "pays the player for the work done for the community of the speaker", "true", value =>
            When(value, story => story.PayWage(), story => story.WageIn("") > 0)),
        new("payBounty", RuleShape.Names, "pays the player for the killed beasts of these visits (areas.json, beasts); without them the line is not shown", "\"VISIT_LOBART_WOLVES\"", value =>
        {
            IReadOnlyList<string> visits = RuleJson.Names(value);
            return new ActionRule(story =>
            {
                foreach (string visit in visits)
                {
                    story.PayBounty(visit);
                }
            })
            {
                CanRun = story => visits.Any(visit => story.BountiesOf(visit) > 0),
                Check = catalog => RuleCatalog.Demand(visits, catalog.Visits, Tr("visit of beasts")),
            };
        }),
        new("payFine", RuleShape.Flag, "the player pays the fine in the community of the speaker; without enough gold the line is not shown", "true", value =>
            When(value, story => story.PayFine(), story => story.FineIn("") > 0 && story.AmountOf(Requirements.ItemRequirements.Gold) >= story.FineIn(""))),
        new("jail", RuleShape.Flag, "takes the player to the cell for all fines", "true", value =>
            When(value, story => story.Imprison(), story => story.FineIn("") > 0) with { TakesOver = true }),
        new("cure", RuleShape.Flag, "heals wounds and fever", "true", value =>
            When(value, story => story.Cure(), _ => true)),
        new("rent", RuleShape.Text, "rents this room (life.json, rooms); the price is a separate action 'gold'", "\"ROOM_LOBART_BARN\"", value =>
        {
            string room = RuleJson.Text(value);
            return new ActionRule(story => story.Rent(room)) { Check = catalog => RuleCatalog.Demand([room], catalog.Rooms, Tr("room")) };
        }),
        new("horse", RuleShape.Text, "gives the player this horse (a character from npcs/); it waits in the stable", "\"npc:horse\"", value =>
        {
            string npc = RuleJson.Text(value);
            return new ActionRule(story => story.GiveHorse(npc)) { Check = catalog => catalog.DemandNpc(npc) };
        }),
        new("patrol", RuleShape.Text, "starts this round of a guard (life.json, patrols); not shown to somebody already on one", "\"PATROL_HARBOUR\"", value =>
        {
            string patrol = RuleJson.Text(value);
            return new ActionRule(story => story.StartPatrol(patrol))
            {
                CanRun = story => !story.IsOnPatrol,
                Check = catalog => RuleCatalog.Demand([patrol], catalog.Patrols, Tr("patrol")),
            };
        }),
        new("pickpocket", RuleShape.Flag, "the player tries to steal from the pocket of the speaker (life.json, pockets); a failure ends the conversation with a fine", "true", value =>
            When(value, story => story.PickPocket(), story => story.PocketChance >= 0)),
    ];

    private static ActionRule When(System.Text.Json.JsonElement value, Action<IStory> run, Func<IStoryView, bool> canRun) =>
        RuleJson.Flag(value) ? new ActionRule(run) { CanRun = canRun } : new ActionRule(_ => { });
}
