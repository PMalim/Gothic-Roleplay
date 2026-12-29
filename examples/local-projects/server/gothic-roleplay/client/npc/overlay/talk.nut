// The NPC the hero looks at.
function npcFocused() {
    local id = getFocusNpc();
    return id != null
        && id >= 0
        && id != heroId
        && !playersIs(id)
        && isPlayerDead(id) != true;
}
