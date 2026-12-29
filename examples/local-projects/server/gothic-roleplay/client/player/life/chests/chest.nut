// Chests of the world. What is in them and who may open them is up to the server.
function lifeChestUse(mob) {
    local hero = getPlayerPosition(heroId);
    local place = mob.matrix.getTranslation();
    LifeChest.scheme = mob.scemeName.toupper();
    setPlayerAngle(heroId, getVectorAngle(hero.x, hero.z, place.x, place.z));
    CSharpProtocol.send(PlaceUseMessage(format("chest:%.0f,%.0f,%.0f", place.x, place.y, place.z)));
}

// The game would show its own things, which the server knows nothing about.
addEventHandler("onMobInterStartInteraction", function(id, mob) {
    if (id != heroId || mob.scemeName.toupper().find("CHEST") != 0) {
        return;
    }

    cancelEvent();
    if (!playerFocusBlocked()) {
        lifeChestUse(mob);
    }
});
