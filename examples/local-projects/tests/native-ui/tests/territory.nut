function enter(name, kind, attitude) {
    CSharpProtocol.handlers[TerritoryMessage]({ name = name, kind = kind, attitude = attitude, score = 0 });
    frame();
}

function skip(time) {
    for (local passed = 0; passed < time; passed += 100) {
        frame(100);
    }
}

function banner() {
    enter("Farma Lobarta", "farm", "friend");
    skip(TerritoryFadeIn);
    local shown = Territory.banner;
    check("name of the place", shown.shown() && shown.parts[0].light.text == "Farma Lobarta");
    check("kind and relation", shown.parts[1].light.text == tr("Farm") + "  -  " + tr("Friendship"));
    check("friends get no warning", !shown.parts[2].light.shown);
    local name = shown.parts[0];
    local width = uiTextWidth(name.light.text, name.font, TerritoryBannerNameZoom);
    check("name in the middle", abs(name.light.x + width / 2 - Ui.width / 2) <= 2);
    check("name bigger than the rest", name.light.scale > shown.parts[1].light.scale);
    check("name above the relation", name.light.y + uiPx(30) < shown.parts[1].light.y);
}

function warning() {
    enter("Farma Lobarta", "farm", "hostile");
    skip(TerritoryFadeIn);
    check("enemies are told to keep the weapon away", Territory.banner.parts[2].light.shown);
}

function fades() {
    skip(TerritoryStay + TerritoryFadeOut + 300);
    check("the banner goes away", Territory.place == null && Territory.banner == null);
    check("appears and disappears softly", territoryStrength(0) == 0.0 && territoryStrength(TerritoryFadeIn) == 1.0
        && territoryStrength(TerritoryFadeIn + TerritoryStay + TerritoryFadeOut / 2) == 0.5);
}

function gone() {
    return Territory.place == null && Territory.banner == null;
}

function windowEndsIt() {
    enter("Khorinis", "city", "neutral");
    skip(TerritoryFadeIn);
    check("shown before the window", Territory.banner != null && Territory.banner.shown());
    local shown = Territory.banner;
    Ui.open("menu.main");
    frame();
    check("a window hides it", gone() && !shown.shown());
    Ui.closeView("menu.main");
    skip(TerritoryFadeIn);
    check("it does not return after the window", gone());

    Ui.open("menu.main");
    frame();
    enter("Khorinis", "city", "neutral");
    Ui.closeView("menu.main");
    skip(TerritoryFadeIn);
    check("nor when the news came behind a window", gone());
}

function longName() {
    enter("Bardzo dluga nazwa miejsca, ktorej nikt nie zmiescilby na malym ekranie w tej wielkosci", "camp", "cold");
    skip(TerritoryFadeIn);
    local name = Territory.banner.parts[0].light;
    check("a long name fits the screen", name.x >= 0);
}

finish(function() {
    banner();
    warning();
    fades();
    windowEndsIt();
    longName();
});
