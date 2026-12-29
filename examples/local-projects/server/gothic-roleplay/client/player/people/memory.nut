// Names, relations and notes given by the player to others.
PlayerMemory <- {
    nameLength = 28,
    noteLength = 120,
    records = {},
};

function playerMemoryEmpty() {
    return { name = "", relation = PlayerRelations[0].id, note = "" };
}

function playerMemoryText(saved, field, length) {
    if (!(field in saved) || typeof saved[field] != "string") {
        return "";
    }

    local text = playerTextDecode(saved[field]);
    return text.len() > length ? text.slice(0, length) : text;
}

function playerMemoryLoad(key) {
    local record = playerMemoryEmpty();
    local saved = playerStorageRead("known." + key);

    if (typeof saved == "table") {
        record.name = playerMemoryText(saved, "name", PlayerMemory.nameLength);
        record.note = playerMemoryText(saved, "note", PlayerMemory.noteLength);
        record.relation = playerRelation(playerMemoryText(saved, "relation", 32)).id;
    }

    return record;
}

function playerMemoryOf(key) {
    if (key == "") {
        return playerMemoryEmpty();
    }

    if (!(key in PlayerMemory.records)) {
        PlayerMemory.records[key] <- playerMemoryLoad(key);
    }

    return PlayerMemory.records[key];
}

function playerMemoryIsEmpty(key) {
    local record = playerMemoryOf(key);
    return record.name == "" && record.note == "" && playerRelationIsStranger(record.relation);
}

function playerMemorySave(key, name, relation, note) {
    local record = playerMemoryEmpty();
    record.name = strip(name);
    record.relation = playerRelation(relation).id;
    record.note = strip(note);

    if (record.name == "" && record.note == "" && playerRelationIsStranger(record.relation)) {
        playerMemoryForget(key);
        return;
    }

    PlayerMemory.records[key] <- record;
    playerStorageWrite("known." + key, {
        name = playerTextEncode(record.name),
        relation = record.relation,
        note = playerTextEncode(record.note),
    });
}

function playerMemoryForget(key) {
    PlayerMemory.records[key] <- playerMemoryEmpty();
    playerStorageRemove("known." + key);
}
