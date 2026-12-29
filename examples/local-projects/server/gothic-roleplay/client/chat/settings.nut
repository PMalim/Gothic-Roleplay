// Size and look of the chat, remembered on this computer.
ChatLimits <- {
    width = { low = 30, high = 100, step = 5, usual = 70 },
    rows = { low = 4, high = 20, step = 1, usual = 10 },
    text = { low = 80, high = 160, step = 10, usual = 100 },
    back = { low = 0, high = 90, step = 10, usual = 0 },
};

ChatSettings <- { values = null };

function chatSettings() {
    if (ChatSettings.values == null) {
        ChatSettings.values = chatSettingsLoad();
    }

    return ChatSettings.values;
}

function chatSettingsLoad() {
    local saved = uiStored("chat");
    local values = {};

    foreach (name, limit in ChatLimits) {
        local value = typeof saved == "table" && name in saved ? saved[name] : null;
        local isNumber = typeof value == "integer" || typeof value == "float";
        values[name] <- isNumber ? uiClamp(value.tointeger(), limit.low, limit.high) : limit.usual;
    }

    return values;
}

function chatSettingsSet(name, value) {
    local limit = ChatLimits[name];
    chatSettings()[name] = uiClamp(value.tointeger(), limit.low, limit.high);
    uiStore("chat", chatSettings());
    chatView().useSettings(chatSettings());
}

function chatSettingsReset() {
    foreach (name, limit in ChatLimits) {
        chatSettingsSet(name, limit.usual);
    }
}
