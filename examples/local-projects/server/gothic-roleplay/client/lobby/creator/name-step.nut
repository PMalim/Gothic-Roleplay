// Step of the creator: the name.
class LobbyNameStep {
    title = tr("Name");
    shot = "body";

    function build(panel, creator) {
        local draft = creator.draft;
        panel.add(UiText({ text = tr("Name and sex"), color = UiTheme.flatValue }));

        if (draft.key != "") {
            panel.add(UiText({ text = draft.name, color = UiTheme.flatLit }));
        } else {
            local input = lobbyInput(panel, tr("Character name"), {
                text = draft.name,
                maxLength = 18,
                placeholder = tr("e.g. Edgar of Khorinis"),
                onChange = @(control, text) draft.name = text,
                onSubmit = @(control, text) creator.next(),
            });
            Ui.setFocus(input);
            panel.add(UiText({
                text = tr("From 3 to 18 letters. Other players will only learn it once you introduce yourself."),
                wrap = true,
                color = UiTheme.flatDim,
            }));
        }

        local row = panel.add(UiRow({ gap = 8 }));
        foreach (item in [[false, tr("Male")], [true, tr("Female")]]) {
            local female = item[0];
            row.add(UiFlatButton({
                text = item[1],
                h = 40,
                flex = 1,
                active = draft.look.female == female,
                onClick = function(button) {
                    draft.chooseSex(female);
                    creator.refresh();
                },
            }));
        }
    }
}
