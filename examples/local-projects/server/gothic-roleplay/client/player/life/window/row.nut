// One row of such a window.
class LifeRowView {
    constructor(view, parent, message, index) {
        local row = parent.add(UiRow({ gap = 12 }));
        if (message.items[index] != "") {
            row.add(UiFlatItem({
                w = 44,
                h = 44,
                instance = message.items[index],
                amount = message.amounts[index],
                interactive = false,
            }));
        }

        local texts = row.add(UiPanel({ flex = 1, gap = 2, scroll = "none" }));
        texts.add(UiText({ text = message.names[index], wrap = true, color = UiTheme.flatValue }));
        if (message.notes[index] != "") {
            texts.add(UiText({ text = message.notes[index], wrap = true, color = UiTheme.flatDim }));
        }

        local key = message.keys[index];
        foreach (button in lifePairs(message.rowButtons[index])) {
            row.add(UiFlatButton({
                text = button.right,
                w = -1,
                h = 28,
                tag = button.left,
                onClick = @(button) view.ref().act(button.tag, key),
            }));
        }
    }
}
