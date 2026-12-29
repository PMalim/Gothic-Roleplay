// The own character.
class PlayerHero extends PlayerPerson {
    function value(read) {
        local result = exists() ? read(id) : null;
        return result != null ? result : 0;
    }

    function strength() {
        return value(getPlayerStrength);
    }

    function dexterity() {
        return value(getPlayerDexterity);
    }

    function mana() {
        return value(getPlayerMana);
    }

    function maxMana() {
        return value(getPlayerMaxMana);
    }

    function level() {
        return value(getPlayerLevel);
    }

    function guild() {
        return value(getPlayerGuild);
    }
}
