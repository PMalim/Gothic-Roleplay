// Hides the bars of the game.
HudNativeBars <- [HUD_HEALTH_BAR, HUD_MANA_BAR, HUD_SWIM_BAR, HUD_FOCUS_BAR];

addEventHandler("onInit", function() {
    foreach (bar in HudNativeBars) {
        setHudMode(bar, HUD_MODE_HIDDEN);
    }
});
