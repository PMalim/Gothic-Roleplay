// A trade with another player: what the server said last, prepared for the window.
function exchangeThing(instance, title, amount) {
    return { instance = instance, title = title, amount = amount };
}

function exchangeGoldOf(things) {
    foreach (thing in things) {
        if (thing.instance.toupper() == PlayerGoldInstance) {
            return thing.amount;
        }
    }

    return 0;
}

// Gold has its own line, so it is not among the tiles.
function exchangeWithoutGold(things) {
    return things.filter(@(i, thing) thing.instance.toupper() != PlayerGoldInstance);
}

function exchangeReceived(message) {
    local things = [];
    foreach (i, instance in message.received) {
        things.append(exchangeThing(instance, message.receivedTitles[i], message.receivedAmounts[i]));
    }

    return things;
}

function exchangeTitle(instance) {
    foreach (entry in playerItemEntries()) {
        if (entry.instance.toupper() == instance.toupper()) {
            return entry.title;
        }
    }

    return instance;
}

function exchangeGiven(message) {
    local things = [];
    foreach (i, instance in message.given) {
        things.append(exchangeThing(instance, exchangeTitle(instance), message.givenAmounts[i]));
    }

    return things;
}

// What the hero can still add. Worn things stay on the hero.
function exchangeLeft(message) {
    local left = {};
    foreach (i, instance in message.left) {
        left[instance.toupper()] <- message.leftAmounts[i];
    }

    local given = {};
    foreach (i, instance in message.given) {
        given[instance.toupper()] <- message.givenAmounts[i];
    }

    local things = [];
    foreach (entry in playerItemEntries()) {
        local key = entry.instance.toupper();
        if (entry.equipped || !(key in left)) {
            continue;
        }

        local offered = key in given ? given[key] : 0;
        local amount = uiMin(left[key], entry.amount - offered);
        if (amount > 0) {
            things.append(exchangeThing(entry.instance, entry.title, amount));
        }
    }

    return things;
}

function exchangeSignature(things) {
    local text = "";
    foreach (thing in things) {
        text += thing.instance + ":" + thing.amount + ";";
    }

    return text;
}
