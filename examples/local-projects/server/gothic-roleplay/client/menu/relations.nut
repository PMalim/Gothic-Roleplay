// Data of the page with relations.
MenuAttitudes <- {
    friend = { title = tr("Friendship"), color = [128, 168, 112, 255] },
    neutral = { title = tr("Neutrality"), color = [172, 168, 160, 255] },
    cold = { title = tr("Coldness"), color = [204, 152, 84, 255] },
    hostile = { title = tr("Hostility"), color = [196, 90, 70, 255] },
    attack = { title = tr("Fight"), color = [208, 62, 48, 255] },
};

MenuRelations <- { places = [], npcs = [], people = [], guild = "", loaded = false };

function menuAttitude(id) {
    return id in MenuAttitudes ? MenuAttitudes[id] : MenuAttitudes.neutral;
}

function menuRelationsAsk() {
    CSharpProtocol.send(RelationsRequestMessage(true));
}

function menuRelationsPeople() {
    if (MenuRelations.people.len() > 0) {
        return MenuRelations.people;
    }

    local known = [];
    foreach (record in PlayerMemory.records) {
        if (record.name != "") {
            known.append(clone record);
        }
    }

    return known;
}

CSharpProtocol.on(RelationsMessage, function(message) {
    MenuRelations.loaded = true;
    MenuRelations.guild = message.guild;
    MenuRelations.places = [];
    MenuRelations.npcs = [];
    MenuRelations.people = [];

    foreach (i, name in message.placeNames) {
        MenuRelations.places.append({
            name = name,
            about = territoryKind(message.placeKinds[i]),
            score = message.placeScores[i],
            attitude = message.placeAttitudes[i],
        });
    }

    foreach (i, name in message.npcNames) {
        local label = message.npcLabels[i];
        local place = message.npcPlaces[i];

        MenuRelations.npcs.append({
            name = name,
            about = label != "" && place != "" ? label + ", " + place : label + place,
            score = message.npcScores[i],
            attitude = message.npcAttitudes[i],
        });
    }

    foreach (i, name in message.personNames) {
        MenuRelations.people.append({
            name = name,
            relation = message.personRelations[i],
            note = message.personNotes[i],
        });
    }

    local window = Ui.opened("menu.relations");
    if (window != null) {
        window.tag.showRows();
    }

    if (CharacterCard.tab == "relations") {
        characterWindowRefresh();
    }
});
