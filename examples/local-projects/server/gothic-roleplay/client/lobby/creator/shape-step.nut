// Step of the creator: height and build.
class LobbyShapeStep {
    title = tr("Body");
    shot = "body";

    function build(panel, creator) {
        local draft = creator.draft;
        local limits = LobbyLooks;

        panel.add(UiText({ text = tr("Height"), color = UiTheme.flatValue }));
        panel.add(UiSlider({
            min = limits.lowestHeight,
            max = limits.highestHeight,
            step = 1,
            value = draft.look.height,
            textFor = @(value) lobbyHeightText({ female = draft.look.female, height = value }),
            onChange = function(control, value) {
                draft.look.height = value.tointeger();
                creator.show();
            },
        }));

        panel.add(UiText({ text = tr("Build"), color = UiTheme.flatValue }));
        panel.add(UiSlider({
            min = limits.thinnest,
            max = limits.widest,
            step = 5,
            value = draft.look.build,
            textFor = @(value) (value > 0 ? "+" : "") + value.tointeger(),
            onChange = function(control, value) {
                draft.look.build = value.tointeger();
                creator.show();
            },
        }));

        local row = panel.add(UiRow({ gap = 6 }));
        foreach (item in [[tr("Thin"), -40], [tr("Average"), 0], [tr("Stocky"), 60], [tr("Fat"), 120]]) {
            local build = item[1];
            row.add(UiFlatButton({
                text = item[0],
                h = 30,
                flex = 1,
                active = draft.look.build == build,
                onClick = function(button) {
                    draft.look.build = build;
                    creator.refresh();
                },
            }));
        }
    }
}
