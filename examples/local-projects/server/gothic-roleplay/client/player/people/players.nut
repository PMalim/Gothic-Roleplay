// All players in the world.
Players <- {
    byId = {},
};

function playersIs(id) {
    return id != null && id >= 0 && id < getMaxSlots();
}

function playersGet(id) {
    return id in Players.byId ? Players.byId[id] : null;
}

function playersEnsure(id) {
    if (!(id in Players.byId)) {
        Players.byId[id] <- id == heroId ? PlayerHero(id) : PlayerPerson(id);
    }

    return Players.byId[id];
}

function playersHero() {
    local hero = playersEnsure(heroId);

    if (!(hero instanceof PlayerHero)) {
        local created = PlayerHero(heroId);
        created.key = hero.key;
        created.head = hero.head;
        created.face = hero.face;
        created.nick = hero.nick;
        Players.byId[heroId] <- created;
        return created;
    }

    return hero;
}

function playersOthers() {
    return Players.byId.values().filter(@(i, person) !person.isHero() && person.exists());
}

function playersNear() {
    return playersOthers().filter(@(i, person) person.isNear());
}

function playersByKey(key) {
    foreach (person in Players.byId) {
        if (key != "" && person.key == key) {
            return person;
        }
    }

    return null;
}

addEventHandler(
    "onPlayerCreate",
    function(id) {
        if (!playersIs(id)) {
            return;
        }

        local person = playersEnsure(id);
        local nick = getPlayerName(id);
        person.nick = nick != null ? nick : "";
        person.restoreName();
    },
    1
);

addEventHandler("onPlayerSpawn", function(id) {
    local person = playersGet(id);
    if (person != null) {
        person.restoreName();
    }
});

addEventHandler("onPlayerChangeNickname", function(id, nick) {
    local person = playersGet(id);
    if (person == null || nick == person.shownName) {
        return;
    }

    person.nick = nick;
    person.restoreName();
});

addEventHandler("onPlayerDestroy", function(id) {
    if (id in Players.byId) {
        Players.byId[id].id = -1;
        delete Players.byId[id];
    }
});
