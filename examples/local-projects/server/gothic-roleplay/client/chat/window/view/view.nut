// The chat window: tabs of channels, their logs and the line for typing.
class ChatView {
    window = null;
    tabs = null;
    logs = null;
    channel = 0;
    log = null;
    input = null;
    entry = null;
    modeButton = null;
    mode = null;
    spoken = null;

    constructor() {
        window = ChatWindow({
            anchor = "top-left",
            x = 10,
            y = 10,
            w = "70%",
            padding = 8,
            gap = 8,
        });

        tabs = [];
        logs = [];
        spoken = [];
        local heads = window.add(UiRow({ gap = 4 }));

        foreach (entry in ChatChannels) {
            tabs.append(heads.add(ChatTab({
                icon = entry.icon,
                tooltip = entry.title + ": " + uiPl(entry.hint),
                onClick = @(tab) tab.tag.useChannel(tab.tag.tabs.find(tab)),
            })));

            logs.append(window.add(UiLog({
                keepsFocus = true,
                quiet = true,
                visible = false,
                fadeTime = 140,
            })));

            spoken.append(chatMode(entry.modes[0]));
        }

        entry = window.add(UiRow({ visible = false, gap = 8 }));
        modeButton = entry.add(UiFlatButton({
            w = 80,
            h = UiTheme.rowHeight,
            keepsFocus = true,
            tooltip = tr("Tab: speech, shout, whisper"),
            onClick = @(button) button.tag.cycleMode(1),
        }));

        input = entry.add(ChatInput({
            flat = true,
            flex = 1,
            maxLength = 200,
            onSubmit = @(field, text) field.view.send(text),
        }));

        window.tag = weakref();
        input.view = weakref();
        modeButton.tag = weakref();
        local field = input;

        foreach (i, entry in logs) {
            tabs[i].tag = weakref();
            entry.onSelect = @(clicked) field.clearSelection();
        }

        useChannel(0);
        useSettings(chatSettings());
        window.show();
    }

    function useSettings(values) {
        window.set({ w = values.width + "%" });
        window.setBack(values.back);
        foreach (entry in logs) {
            entry.set({ visibleRows = values.rows, zoom = values.text / 100.0 });
        }
    }

    function isShown() {
        return window.isOpen();
    }

    function show(on) {
        if (on) {
            window.show();
            return;
        }

        stop();
        window.hide();
    }
}
