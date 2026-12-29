// Items that can be used, as described by the server.
ItemCatalog <- { known = {} };

function itemCatalogFind(instance) {
    local key = instance.toupper();
    return key in ItemCatalog.known ? ItemCatalog.known[key] : null;
}

function itemCatalogHas(instance) {
    return itemCatalogFind(instance) != null;
}

function itemCatalogUsable(instance) {
    local entry = itemCatalogFind(instance);
    return entry != null && entry.usable;
}

function itemCatalogLines(text) {
    if (text == "") {
        return [];
    }

    return split(text, "\n").map(function(line) {
        local at = line.find("|");
        if (at == null) {
            return { text = line, count = "" };
        }

        return { text = line.slice(0, at), count = line.slice(at + 1) };
    });
}

function itemUseSend(instance) {
    CSharpProtocol.send(ItemUseMessage(instance));
}

CSharpProtocol.on(ItemCatalogMessage, function(message) {
    if (message.first) {
        ItemCatalog.known = {};
    }

    foreach (i, instance in message.items) {
        ItemCatalog.known[instance] <- {
            title = message.titles[i],
            lines = itemCatalogLines(message.lines[i]),
            health = message.health[i],
            mana = message.mana[i],
            usable = message.usable[i],
            value = message.values[i],
        };
    }
});

CSharpProtocol.on(NoticeMessage, function(message) {
    Ui.toast(message.text);
});
