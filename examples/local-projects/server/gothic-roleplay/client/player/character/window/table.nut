// A part of the character window: a title over a line and rows with a name and a value.
function characterAddTitle(parent, title) {
    local column = parent.add(UiPanel({ gap = 2, scroll = "none" }));
    column.add(UiText({ text = title, color = UiTheme.flatTitle }));
    column.add(UiSeparator());
}

function characterAddRow(parent, name, value) {
    local row = parent.add(UiRow({ gap = 12 }));
    row.add(UiText({ text = name, flex = 1, color = UiTheme.flatText }));
    row.add(UiText({ text = value, w = -1, color = UiTheme.flatText }));
}

function characterAddTable(parent, title, lines) {
    local table = parent.add(UiPanel({ gap = 6, scroll = "none" }));
    characterAddTitle(table, title);
    foreach (line in lines) {
        characterAddRow(table, line.name, line.value);
    }
}
