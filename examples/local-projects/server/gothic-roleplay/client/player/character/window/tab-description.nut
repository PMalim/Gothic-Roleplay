// Tab: how others see the character.
class CharacterDescriptionTab {
    area = null;
    state = null;
    button = null;

    constructor(body, view) {
        local part = this;
        body.add(UiText({
            text = tr("How do others see you? Everybody nearby can read this with the left Ctrl."),
            wrap = true,
            color = UiTheme.flatDim,
        }));

        area = body.add(UiTextArea({
            flat = true,
            h = "74%",
            text = characterDraft(),
            maxLength = CharacterDescriptionLength,
            placeholder = tr("Height, scars, clothes, the way you walk..."),
            enabled = CharacterCard.loaded,
            onChange = @(input, text) part.changed(text),
            onSubmit = @(input, text) part.save(),
        }));

        local row = body.add(UiRow({ gap = 10 }));
        state = row.add(UiText({ flex = 1, color = UiTheme.flatDim }));
        button = row.add(UiFlatButton({
            text = tr("Save description"),
            w = 180,
            h = 30,
            onClick = @(button) part.save(),
        }));
        refresh();
    }

    function changed(text) {
        characterWrite(text);
        refresh();
    }

    function refresh() {
        local isChanged = CharacterCard.draft != null;
        local count = area.text.len() + " / " + CharacterDescriptionLength;
        state.set({ text = isChanged ? count + "   " + tr("Not saved yet") : count });
        button.set({ enabled = isChanged && CharacterCard.loaded });
    }

    function save() {
        if (CharacterCard.loaded && CharacterCard.draft != null) {
            CSharpProtocol.send(DescriptionSaveMessage(CharacterCard.draft));
        }
    }
}
