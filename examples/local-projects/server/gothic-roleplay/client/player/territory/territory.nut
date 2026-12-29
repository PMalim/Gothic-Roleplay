// Shows the banner when the player walks into a territory.
TerritoryFadeIn <- 700;
TerritoryStay <- 3600;
TerritoryFadeOut <- 1300;

Territory <- {
    place = null,
    since = 0,
    banner = null,
};

function territoryHint(attitude) {
    if (attitude == "hostile") {
        return tr("Keep your weapon sheathed or they will attack at once.");
    }

    return attitude == "attack" ? tr("They want your blood.") : "";
}

function territoryEnter(name, kind, attitude) {
    local relation = menuAttitude(attitude);
    Territory.place = {
        name = name,
        relation = territoryKind(kind) + "  -  " + relation.title,
        hint = territoryHint(attitude),
        color = relation.color,
    };
    Territory.since = getTickCount();
}

function territoryStrength(passed) {
    if (passed < TerritoryFadeIn) {
        local left = 1.0 - passed / TerritoryFadeIn.tofloat();
        return 1.0 - left * left;
    }

    local leaving = passed - TerritoryFadeIn - TerritoryStay;
    return leaving <= 0 ? 1.0 : uiMax(0.0, 1.0 - leaving / TerritoryFadeOut.tofloat());
}

function territoryHidden() {
    local window = Ui.activeWindow();
    return NpcbEditor.visible || NpcbCam.on || (window != null && !(window instanceof ChatWindow));
}

function territoryForget() {
    Territory.place = null;

    if (Territory.banner != null) {
        Territory.banner.hide();
        Territory.banner = null;
    }
}

function territoryUpdate(now) {
    if (Territory.place == null) {
        return;
    }

    if (territoryHidden()) {
        // It belongs to the moment of walking in, so it does not come back after the window.
        territoryForget();
        return;
    }

    local strength = territoryStrength(now - Territory.since);
    if (strength <= 0.0 && now - Territory.since > TerritoryFadeIn) {
        territoryForget();
        return;
    }

    if (Territory.banner == null) {
        Territory.banner = TerritoryBanner();
    }

    Territory.banner.draw(Territory.place, strength);
}

CSharpProtocol.on(TerritoryMessage, function(message) {
    territoryEnter(message.name, message.kind, message.attitude);
});

addEventHandler("onRender", function() {
    territoryUpdate(getTickCount());
});
