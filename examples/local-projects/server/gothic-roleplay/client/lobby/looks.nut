// Looks the server allows, and random ones.
LobbyLooks <- {
    heads = [[], []],
    tones = [[], []],
    lowestHeight = 100,
    highestHeight = 100,
    thinnest = 0,
    widest = 0,
};

LobbyBodies <- ["HUM_BODY_NAKED0", "HUM_BODY_BABE0"];
LobbyFemaleOverlay <- "HUMANS_BABE.MDS";
LobbyCentimetres <- [181, 170];

function lobbyLooksRead(message) {
    LobbyLooks.heads = [message.maleHeads, message.femaleHeads];
    LobbyLooks.tones = [[], []];
    LobbyLooks.lowestHeight = message.limits[0];
    LobbyLooks.highestHeight = message.limits[1];
    LobbyLooks.thinnest = message.limits[2];
    LobbyLooks.widest = message.limits[3];

    foreach (line in message.tones) {
        local parts = split(line, "|");
        LobbyLooks.tones[parts[0].tointeger()].append({
            skin = parts[1].tointeger(),
            name = parts[2],
            faces = split(parts[3], ",").map(@(face) face.tointeger()),
        });
    }
}

function lobbySex(look) {
    return look.female ? 1 : 0;
}

function lobbyTone(look) {
    foreach (tone in LobbyLooks.tones[lobbySex(look)]) {
        if (tone.skin == look.skin) {
            return tone;
        }
    }

    return LobbyLooks.tones[lobbySex(look)][0];
}

function lobbyHeightText(look) {
    return (LobbyCentimetres[lobbySex(look)] * look.height / 100.0 + 0.5).tointeger() + " cm";
}

function lobbySkinTexture(skin) {
    return "HUM_BODY_NAKED_V" + skin + "_C0.TGA";
}

function lobbyRandom(list) {
    return list[rand() % list.len()];
}

function lobbyRandomLook(female) {
    local sex = female ? 1 : 0;
    local tone = lobbyRandom(LobbyLooks.tones[sex]);

    return {
        female = female,
        skin = tone.skin,
        head = lobbyRandom(LobbyLooks.heads[sex]),
        face = lobbyRandom(tone.faces),
        height = 96 + rand() % 9,
        build = -20 + rand() % 61,
    };
}
