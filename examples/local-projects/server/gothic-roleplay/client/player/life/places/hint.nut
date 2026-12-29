// The hint next to a place that can be used.
LifeHintTop <- 0.74;
LifeHintShadow <- [0, 0, 0, 220];

class LifeHint {
    shadow = null;
    label = null;

    constructor() {
        shadow = UiGlyphs(UiTheme.font);
        label = UiGlyphs(UiTheme.font);
    }

    function draw(text) {
        local x = (Ui.width - uiTextWidth(text, UiTheme.font)) / 2;
        local y = (Ui.height * LifeHintTop).tointeger();
        local step = uiMax(1, uiPx(1));
        shadow.draw(x + step, y + step, text, LifeHintShadow);
        label.draw(x, y, text, UiTheme.flatText);
    }

    function hide() {
        shadow.hide();
        label.hide();
    }
}

LifeHints <- { shown = null };

function lifeHintWanted() {
    return LifePlaces.near != null
        && !playerFocusBlocked()
        && !playerFocusUsesHands()
        && !rideLocal()
        && Ui.opened("player.crafting.progress") == null
        && Ui.opened("player.work") == null
        && !lifePlaceCovered(getFocusNpc());
}

addEventHandler("onRender", function() {
    if (!lifeHintWanted()) {
        if (LifeHints.shown != null) {
            LifeHints.shown.hide();
            LifeHints.shown = null;
        }

        return;
    }

    if (LifeHints.shown == null) {
        LifeHints.shown = LifeHint();
    }

    LifeHints.shown.draw(LifePlaces.near.hint + "  [Ctrl]");
});
