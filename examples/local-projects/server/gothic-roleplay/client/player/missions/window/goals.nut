// One goal of a mission.
class MissionGoalRow extends UiRow {
    constructor(goal) {
        base.constructor({ gap = 10 });
        local complete = goal.have >= goal.need;

        add(UiFlatItem({ w = 34, h = 34, instance = goal.instance, interactive = false }));
        add(UiText({ text = goal.title, flex = 1, color = UiTheme.flatText }));
        add(UiText({
            text = goal.have + " / " + goal.need,
            w = -1,
            color = complete ? UiTheme.flatLit : UiTheme.flatValue,
        }));
    }
}
