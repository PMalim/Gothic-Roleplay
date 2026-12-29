// Places used with the left Ctrl. The server checks everything again.
LifePlaceHeight <- 300.0;
LifePlaceLook <- 200;

// Somebody alive this close is talked to, even next to a place.
LifePlaceTalk <- 250.0;

LifePlaces <- {
    list = [],
    near = null,
    checkedAt = 0,
};

CSharpProtocol.on(PlacesMessage, function(message) {
    lifePropsClear();
    LifePlaces.list = [];
    LifePlaces.near = null;
    foreach (i, id in message.ids) {
        local place = {
            id = id,
            hint = message.hints[i],
            x = message.x[i],
            y = message.y[i],
            z = message.z[i],
            angle = message.angles[i],
            reach = message.reach[i],
            model = message.models[i],
        };
        LifePlaces.list.append(place);
        if (place.model != "") {
            lifePropAdd(place);
        }
    }
});

function lifePlaceFind() {
    local hero = getPlayerPosition(heroId);
    local best = null;
    local bestDistance = 0.0;
    if (hero == null) {
        return null;
    }

    foreach (place in LifePlaces.list) {
        local distance = getDistance2d(hero.x, hero.z, place.x, place.z);
        local isNear = distance <= place.reach && fabs(hero.y - place.y) <= LifePlaceHeight;
        if (isNear && (best == null || distance < bestDistance)) {
            best = place;
            bestDistance = distance;
        }
    }

    return best;
}

function lifePlaceCovered(target) {
    local hero = getPlayerPosition(heroId);
    local isAlive = target >= 0 && isPlayerDead(target) != true;
    local other = isAlive ? getPlayerPosition(target) : null;
    return other != null && getDistance2d(hero.x, hero.z, other.x, other.z) <= LifePlaceTalk;
}

function lifePlaceUse() {
    local place = lifePlaceFind();
    if (place == null || lifePlaceCovered(getFocusNpc())) {
        return false;
    }

    CSharpProtocol.send(PlaceUseMessage(place.id));
    return true;
}

addEventHandler("onRender", function() {
    local now = getTickCount();
    if (LifePlaces.list.len() > 0 && now - LifePlaces.checkedAt >= LifePlaceLook) {
        LifePlaces.checkedAt = now;
        LifePlaces.near = lifePlaceFind();
    }
});
