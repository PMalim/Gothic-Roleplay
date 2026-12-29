// The chosen mission.
class MissionDetails {
    view = null;
    box = null;

    constructor(owner, parent) {
        view = owner.weakref();
        box = parent.add(UiPanel({ flex = 1, h = 320, gap = 8 }));
    }

    function show(mission) {
        box.clear();
        box.first = 0;

        if (mission == null) {
            addText(
                Missions.loaded
                    ? tr("You have no missions yet. Ask people for work: look at somebody and press the left Ctrl.")
                    : tr("Waiting for the server..."),
                UiTheme.flatDim
            );
            return;
        }

        addText(mission.title, UiTheme.flatTitle);
        if (mission.giver != "") {
            addText(tr("Given by: ") + mission.giver, UiTheme.flatDim);
        }

        addText(mission.text, UiTheme.flatText);
        foreach (goal in mission.goals) {
            box.add(MissionGoalRow(goal));
        }

        if (mission.reward != "") {
            addText(mission.reward, UiTheme.flatValue);
        }

        if (!mission.done) {
            addAbandon(mission);
        }
    }

    function addText(text, color) {
        box.add(UiText({ text = text, wrap = true, color = color }));
    }

    function addAbandon(mission) {
        local owner = view;
        box.add(UiFlatButton({
            text = tr("Abandon mission"),
            h = 30,
            tag = mission,
            onClick = @(button) owner.askAbandon(button.tag),
        }));
    }
}
