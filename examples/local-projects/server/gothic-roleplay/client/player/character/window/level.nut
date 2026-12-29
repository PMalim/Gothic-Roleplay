// The level with the way to the next one and the learning points.
function characterAddLevel(parent) {
    local column = parent.add(UiPanel({ gap = 6, scroll = "none" }));
    local title = column.add(UiRow({ gap = 16 }));
    title.add(UiText({ text = tr("Level") + " " + PlayerLife.level, w = -1, color = UiTheme.flatText }));
    title.add(UiText({
        text = PlayerLife.experience + " / " + PlayerLife.to + " " + tr("experience"),
        flex = 1,
        align = "center",
        color = UiTheme.flatText,
    }));
    title.add(UiText({ text = tr("Learning points: ") + PlayerLife.points, w = -1, color = UiTheme.flatText }));

    local whole = uiMax(1, PlayerLife.to - PlayerLife.from);
    column.add(UiMeter({
        value = (PlayerLife.experience - PlayerLife.from).tofloat(),
        max = whole.tofloat(),
    }));
}
