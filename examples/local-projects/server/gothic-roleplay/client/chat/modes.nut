// Ways of speaking (speech, shout, whisper...) and what other people say.
ChatModes <- [
    { id = 0, title = tr("Speech"), verb = "", color = [235, 230, 218, 255] },
    { id = 1, title = tr("Whisper"), verb = " szepcze", color = [166, 170, 196, 255] },
    { id = 2, title = tr("Shout"), verb = " krzyczy", color = [255, 158, 110, 255] },
    { id = 3, title = tr("Global"), verb = "", color = [178, 204, 212, 255] },
    { id = 4, title = "OOC", verb = "", color = [176, 176, 168, 255] },
];

function chatMode(id) {
    foreach (mode in ChatModes) {
        if (mode.id == id) {
            return mode;
        }
    }

    return ChatModes[0];
}

function chatModeAfter(channel, mode, step) {
    local count = channel.modes.len();
    return chatMode(channel.modes[(channel.modes.find(mode.id) + step + count) % count]);
}

CSharpProtocol.on(SpeechHeardMessage, function(message) {
    if (playersIs(message.player)) {
        local mode = chatMode(message.mode);
        chatPrintPlayer(message.player, message.text, mode.color, mode.verb, chatChannelOf(mode));
    }
});
