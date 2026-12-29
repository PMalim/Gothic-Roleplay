// Channels, their unread messages and ways of speaking.
function ChatView::useChannel(index) {
    if (log != null) {
        rest(log);
    }

    channel = index;
    log = logs[index];
    log.quiet = !isTyping();

    foreach (i, tab in tabs) {
        logs[i].visible = i == index;
        tab.active = i == index;
    }

    tabs[index].unread = 0;
    modeButton.visible = ChatChannels[index].modes.len() > 1;
    useMode(spoken[index]);
    Ui.invalidate();
}

function ChatView::cycleChannel(step) {
    useChannel((channel + step + ChatChannels.len()) % ChatChannels.len());
}

function ChatView::hear(index, own, text, color, head, headColor) {
    logs[index].append(text, color, head, headColor);

    if (index != channel && !own) {
        tabs[index].unread++;
        Ui.invalidate();
    }
}

function ChatView::announce(text, color) {
    foreach (entry in logs) {
        entry.append(text, color);
    }
}

function ChatView::rest(entry) {
    entry.quiet = true;
    entry.deselect();
    entry.toBottom();
}

function ChatView::useMode(chosen) {
    mode = chosen;
    spoken[channel] = chosen;
    modeButton.set({ text = mode.title });
}

function ChatView::cycleMode(step) {
    useMode(chatModeAfter(ChatChannels[channel], mode, step));
}
