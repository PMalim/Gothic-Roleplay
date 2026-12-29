// Who is on the server now, as the hero knows them: strangers have no name until the player gives them one.
function playerListPeople() {
    local people = [playersHero()];
    local known = playersOthers().filter(@(i, person) person.identified() && person.known());
    local strangers = playersOthers().filter(@(i, person) person.identified() && !person.known());
    known.sort(@(a, b) a.name() <=> b.name());
    strangers.sort(@(a, b) a.id <=> b.id);
    people.extend(known);
    people.extend(strangers);
    return people;
}

// tools/ui-textures/heads.js draws a portrait of each of these heads with each of these faces.
PlayerListHeads <- [
    { names = ["BALD", "FATBALD", "FIGHTER", "PONY", "THIEF", "PSIONIC"], first = 0, last = 136 },
    { names = ["BABE", "BABE1", "BABE4", "BABE6", "BABE8", "BABEHAIR"], first = 137, last = 158 },
];

// The portrait of the head, or null for somebody without a human head, e.g. after /instance.
function playerListFace(person) {
    return playerPortrait(person.head, person.face);
}

function playerPortrait(head, face) {
    local model = head.toupper();
    foreach (group in PlayerListHeads) {
        foreach (name in group.names) {
            if (model == "HUM_HEAD_" + name && face >= group.first && face <= group.last) {
                return "NPCB_HEAD_" + name + "_" + face + ".TGA";
            }
        }
    }

    return null;
}

function playerListPing(id) {
    local ping = getPlayerPing(id);
    return ping != null && ping >= 0 ? ping + " ms" : "";
}

function playerListNote(person) {
    if (person.isHero()) {
        return tr("You");
    }

    local relation = person.relation();
    if (playerRelationIsStranger(relation.id)) {
        return "";
    }

    return relation.title;
}
