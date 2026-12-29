// Effects around characters.
ItemVisualForever <- -1;
ItemVisuals <- { players = {} };

function itemVisualRemove(id, effect) {
    if (!(id in ItemVisuals.players) || !(effect in ItemVisuals.players[id])) {
        return;
    }

    delete ItemVisuals.players[id][effect];
    if (ItemVisuals.players[id].len() == 0) {
        delete ItemVisuals.players[id];
    }

    if (isPlayerCreated(id)) {
        removeEffect(id, effect);
    }
}

function itemVisualAdd(id, effect, millis) {
    itemVisualRemove(id, effect);
    if (!(id in ItemVisuals.players)) {
        ItemVisuals.players[id] <- {};
    }

    ItemVisuals.players[id][effect] <- millis == ItemVisualForever
        ? ItemVisualForever
        : getTickCount() + millis;

    if (isPlayerCreated(id)) {
        addEffect(id, effect);
    }
}

function itemVisualsExpire(now) {
    foreach (id in ItemVisuals.players.keys()) {
        local effects = clone ItemVisuals.players[id];
        foreach (effect, until in effects) {
            if (until != ItemVisualForever && now >= until) {
                itemVisualRemove(id, effect);
            }
        }
    }
}

CSharpProtocol.on(VisualMessage, function(message) {
    if (message.millis == 0) {
        itemVisualRemove(message.player, message.effect);
    } else {
        itemVisualAdd(message.player, message.effect, message.millis);
    }
});

addEventHandler("onPlayerSpawn", function(id) {
    if (!(id in ItemVisuals.players)) {
        return;
    }

    foreach (effect in ItemVisuals.players[id].keys()) {
        removeEffect(id, effect);
        addEffect(id, effect);
    }
});

addEventHandler("onPlayerDestroy", function(id) {
    if (id in ItemVisuals.players) {
        delete ItemVisuals.players[id];
    }
});

addEventHandler("onRender", function() {
    if (ItemVisuals.players.len() > 0) {
        itemVisualsExpire(getTickCount());
    }
});
