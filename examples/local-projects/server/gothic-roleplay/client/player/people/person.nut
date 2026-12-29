// One player, as the hero knows them.
class PlayerPerson {
    id = -1;
    key = "";
    // The head and the face come from the server: the game knows only the look of players nearby.
    head = "";
    face = 0;
    nick = "";
    shownName = null;
    ownColor = null;

    constructor(id) {
        this.id = id;
    }

    function isHero() {
        return id == heroId;
    }

    function exists() {
        return id >= 0 && isPlayerCreated(id);
    }

    function isNear() {
        return exists() && isPlayerStreamed(id) == true;
    }

    function identified() {
        return key != "";
    }

    function memory() {
        return playerMemoryOf(key);
    }

    function known() {
        return memory().name != "";
    }

    function name() {
        if (isHero()) {
            return nick;
        }

        return known() ? memory().name : PlayerRelations[0].title;
    }

    function relation() {
        return playerRelation(memory().relation);
    }

    function note() {
        return memory().note;
    }

    function position() {
        return exists() ? getPlayerPosition(id) : null;
    }

    function distanceTo(other) {
        local here = position();
        local there = other.position();

        if (here == null || there == null) {
            return null;
        }

        return getDistance3d(here.x, here.y, here.z, there.x, there.y, there.z);
    }

    function health() {
        return exists() ? getPlayerHealth(id) : 0;
    }

    function maxHealth() {
        return exists() ? getPlayerMaxHealth(id) : 0;
    }

    function dead() {
        return exists() && isPlayerDead(id) == true;
    }

    function armor() {
        return exists() ? getPlayerArmor(id) : null;
    }

    function weaponMode() {
        return exists() ? getPlayerWeaponMode(id) : 0;
    }

    function remember(name, relation, note) {
        playerMemorySave(key, name, relation, note);
        playerMemorySend(key);
        showName();
    }

    function forget() {
        playerMemoryForget(key);
        playerMemorySend(key);
        showName();
    }

    function showName() {
        if (isHero() || !exists()) {
            return;
        }

        local wanted = name();
        if (shownName != wanted) {
            shownName = wanted;
            setPlayerName(id, wanted);
            callEvent("onPlayerChangeNickname", id, wanted);
        }

        showColor();
    }

    function showColor() {
        if (ownColor == null) {
            local color = getPlayerColor(id);
            ownColor = color != null ? [color.r, color.g, color.b] : PlayerRelations[0].color;
        }

        local stranger = relation().id == PlayerRelations[0].id;
        local color = stranger ? ownColor : relation().color;
        setPlayerColor(id, color[0], color[1], color[2]);
    }

    function restoreName() {
        shownName = null;
        showName();
    }
}
