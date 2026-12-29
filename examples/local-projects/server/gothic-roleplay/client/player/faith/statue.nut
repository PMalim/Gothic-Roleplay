// Kneeling at a statue belongs to the game. The server hears about it and opens the window of the god.
ShrineStatue <- {
    scheme = "INNOS",
    used = false,
    kneeling = false,
};

function shrineStatueIs(id, mob) {
    return id == heroId && mob.scemeName.toupper().find(ShrineStatue.scheme) == 0;
}

function shrineKneel(kneeling) {
    if (ShrineStatue.kneeling == kneeling) {
        return;
    }

    ShrineStatue.kneeling = kneeling;
    if (kneeling) {
        CSharpProtocol.send(ShrineMessage());
    } else {
        Ui.closeView("player.shrine");
    }
}

addEventHandler("onMobInterStartInteraction", function(id, mob) {
    if (shrineStatueIs(id, mob)) {
        ShrineStatue.used = true;
    }
});

addEventHandler("onMobInterStateChange", function(id, mob, from, to) {
    if (shrineStatueIs(id, mob)) {
        ShrineStatue.used = ShrineStatue.used || to == 1;
        shrineKneel(to == 1);
    }
});

addEventHandler("onMobInterStopInteraction", function(id, mob) {
    if (shrineStatueIs(id, mob)) {
        ShrineStatue.used = false;
        shrineKneel(false);
    }
});

// The game would ask about a donation in its own dialogue.
addEventHandler("onRender", function() {
    if (ShrineStatue.used) {
        playerBedSilence();
    }
});
