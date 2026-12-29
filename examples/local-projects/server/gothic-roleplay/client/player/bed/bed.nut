// Lying down and getting up belong to the game. The server only hears about it and gives the rest (docs/kondycja.md).
PlayerBed <- {
    scheme = "BED",
    used = false,
    lying = false,
};

function playerBedIs(mob) {
    return mob.scemeName.toupper().find(PlayerBed.scheme) == 0;
}

function playerBedLie(lying) {
    if (PlayerBed.lying != lying) {
        PlayerBed.lying = lying;
        CSharpProtocol.send(BedMessage(lying));
    }
}

// The game asks "how long do you want to sleep" and moves the time. Its questions show up only for this kind of work.
function playerBedSilence() {
    local production = Daedalus.symbol("PLAYER_MOBSI_PRODUCTION");
    if (production != null && production.getValue() != 0) {
        production.setValue(0);
    }
}

addEventHandler("onMobInterStartInteraction", function(id, mob) {
    if (id == heroId && playerBedIs(mob)) {
        PlayerBed.used = true;
    }
});

addEventHandler("onMobInterStateChange", function(id, mob, from, to) {
    if (id == heroId && playerBedIs(mob)) {
        PlayerBed.used = PlayerBed.used || to == 1;
        playerBedLie(to == 1);
    }
});

addEventHandler("onMobInterStopInteraction", function(id, mob) {
    if (id == heroId && playerBedIs(mob)) {
        PlayerBed.used = false;
        playerBedLie(false);
    }
});

addEventHandler("onRender", function() {
    if (PlayerBed.used) {
        playerBedSilence();
    }
});
