// Earlier messages of the player, brought back with the arrows.
ChatHistory <- {
    limit = 20,
    storageKey = "chat.history",
    sent = null,
    position = 0,
    draft = "",
};

function chatHistoryLoad() {
    if (ChatHistory.sent != null) {
        return;
    }

    ChatHistory.sent = [];
    local saved = playerStorageRead(ChatHistory.storageKey);

    if (typeof saved == "array") {
        foreach (text in saved) {
            ChatHistory.sent.append(playerTextDecode(text));
        }
    }
}

function chatHistoryAdd(text) {
    chatHistoryLoad();
    local sent = ChatHistory.sent;

    if (sent.len() == 0 || sent.top() != text) {
        sent.append(text);
        if (sent.len() > ChatHistory.limit) {
            sent.remove(0);
        }

        playerStorageWrite(ChatHistory.storageKey, sent.map(playerTextEncode));
    }
}

function chatHistoryReset() {
    ChatHistory.position = 0;
    ChatHistory.draft = "";
}

function chatHistoryStep(step, current) {
    chatHistoryLoad();
    local sent = ChatHistory.sent;
    local next = uiClamp(ChatHistory.position + step, 0, sent.len());

    if (next == ChatHistory.position) {
        return current;
    }

    if (ChatHistory.position == 0) {
        ChatHistory.draft = current;
    }

    ChatHistory.position = next;
    return next == 0 ? ChatHistory.draft : sent[sent.len() - next];
}
