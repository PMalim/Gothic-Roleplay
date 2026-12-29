namespace GothicRoleplay.Rules.Actions;

/// <summary>Actions: the market, captions and animations.</summary>
internal static class SceneActions
{
    public static IReadOnlyList<RuleKind<ActionRule>> All { get; } =
    [
        new("market", RuleShape.Text, "opens the market with this id (markets.json)", "\"MARKET_HILDA\"", value =>
        {
            string market = RuleJson.Text(value);
            return new ActionRule(story => story.OpenMarket(market))
            {
                TakesOver = true,
                Opens = market,
                Check = catalog => RuleCatalog.Demand([market], catalog.Markets, Tr("market")),
            };
        }),
        new("end", RuleShape.Flag, "ends the conversation after the answer", "true", value => new ActionRule(_ => { }) { Ends = RuleJson.Flag(value) }),
        new("notice", RuleShape.Text, "a short message on the player's screen", Tr("\"The door is open now.\""), value =>
        {
            string text = RuleJson.Text(value);
            return new ActionRule(story => story.Notice(text));
        }),
        new("shout", RuleShape.Text, "words above the speaker's head, heard by everybody nearby", Tr("\"Guards!\""), value =>
        {
            string text = RuleJson.Text(value);
            return new ActionRule(story => story.Shout(text));
        }),
        new("npcAnimation", RuleShape.Text, "the speaker plays an animation", "\"T_YES\"", value =>
        {
            string animation = RuleJson.Text(value);
            return new ActionRule(story => story.AnimateNpc(animation));
        }),
        new("playerAnimation", RuleShape.Text, "the player plays an animation", "\"T_GREETNOV\"", value =>
        {
            string animation = RuleJson.Text(value);
            return new ActionRule(story => story.AnimatePlayer(animation));
        }),
    ];
}
