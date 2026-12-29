// The two-handed sword of a paladin: worn on the back, drawn into the hand. The game is asked first. It does not always
// listen to a creature that is far away, so afterwards the hand is watched and the worn sword is moved here if needed.
PrologueSwordHand <- "ZS_RIGHTHAND";
PrologueSwordBack <- "ZS_LONGSWORD";
PrologueDrawTime <- 900;

class PrologueSword {
    owner = null;
    checkAt = 0;

    constructor(id) {
        owner = id;
    }

    function body() {
        return Npc(getPlayerPtr(owner));
    }

    function draw(now) {
        drawWeaponQueued(owner, WEAPONMODE_2HS);
        checkAt = now + PrologueDrawTime;
    }

    function keep(now) {
        if (now < checkAt) {
            return;
        }

        checkAt = now + 250;
        if (body().getSlotItem(PrologueSwordHand) != null) {
            return;
        }

        if (getPlayerWeaponMode(owner) != WEAPONMODE_2HS) {
            setPlayerWeaponMode(owner, WEAPONMODE_2HS);
        }

        if (body().getSlotItem(PrologueSwordHand) == null && !move(PrologueSwordBack, PrologueSwordHand)) {
            print("Prologue: a paladin has no sword to draw.");
            checkAt = now + 5000;
        }
    }

    // False: the sword is gone and has to be put on again.
    function sheathe() {
        setPlayerWeaponMode(owner, WEAPONMODE_NONE);
        if (body().getSlotItem(PrologueSwordHand) != null) {
            move(PrologueSwordHand, PrologueSwordBack);
        }

        return getPlayerMeleeWeapon(owner) != null;
    }

    // The same item changes its place, so it keeps its look.
    function move(from, to) {
        local npc = body();
        local item = npc.getSlotItem(from);
        if (item == null) {
            return false;
        }

        npc.removeFromSlot(from, false, true);
        if (npc.getSlotItem(to) == null) {
            npc.putInSlot(to, item, true);
        }

        return true;
    }
}
