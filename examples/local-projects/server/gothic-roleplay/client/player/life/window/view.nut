// The window of a place: the board, chests, letters, the brotherhood.
LifeLongField <- 80;

class LifeWindowView {
    id = "";
    title = null;
    text = null;
    list = null;
    form = null;
    buttons = null;
    fields = null;
    inputs = null;

    constructor(window) {
        fields = "";
        inputs = [];
        local card = window.add(UiCard({
            w = 640,
            padding = 22,
            gap = 10,
            scroll = "none",
            responsive = { small = { w = 580, padding = 16, gap = 6 } },
        }));
        title = card.add(UiText({ text = "", align = "center", font = UiTheme.fontBig, zoom = 0.8, color = UiTheme.flatTitle }));
        card.add(UiOrnament());
        text = card.add(UiText({ text = "", wrap = true, align = "center", color = UiTheme.flatText }));
        list = card.add(UiPanel({ h = 300, gap = 10, responsive = { small = { h = 240 } } }));
        form = card.add(UiPanel({ gap = 6, scroll = "none" }));
        card.add(UiOrnament());
        buttons = card.add(UiRow({ gap = 10 }));
        card.add(UiFlatButton({ text = tr("Close"), h = 32, onClick = @(button) window.close() }));
    }

    function show(message) {
        local isSame = id == message.window;
        local first = isSame ? list.first : 0;
        id = message.window;
        title.set({ text = message.title });
        text.set({ text = message.text, visible = message.text != "" });

        list.clear();
        list.set({ visible = message.keys.len() > 0 });
        local view = this.weakref();
        foreach (i, key in message.keys) {
            LifeRowView(view, list, message, i);
        }
        list.first = first;

        showFields(message.fields, isSame);
        showButtons(message.buttons);
    }

    // What the player has already written stays when only the rows change.
    function showFields(lines, isSame) {
        local wanted = "";
        foreach (line in lines) {
            wanted += line + "\n";
        }

        if (isSame && wanted == fields) {
            return;
        }

        fields = wanted;
        inputs = [];
        form.clear();
        form.set({ visible = lines.len() > 0 });
        foreach (line in lines) {
            local field = lifePair(line);
            local limit = field.right.tointeger();
            form.add(UiText({ text = field.left, color = UiTheme.flatDim }));
            inputs.append(form.add(limit > LifeLongField
                ? UiTextArea({ flat = true, rows = 4, maxLength = limit })
                : UiInput({ flat = true, maxLength = limit })));
        }
    }

    function showButtons(lines) {
        local view = this.weakref();
        buttons.clear();
        buttons.set({ visible = lines.len() > 0 });
        foreach (line in lines) {
            local button = lifePair(line);
            buttons.add(UiFlatButton({
                text = button.right,
                flex = 1,
                h = 32,
                tag = button.left,
                onClick = @(button) view.ref().act(button.tag, ""),
            }));
        }
    }

    function act(action, key) {
        lifeChestTurn(action);
        CSharpProtocol.send(LifeActionMessage(id, action, key, inputs.map(@(input) input.text)));
    }
}
