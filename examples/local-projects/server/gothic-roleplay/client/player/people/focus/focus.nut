// Meeting the player the hero looks at (G).
PlayerFocusKey <- KEY_LCONTROL;
PlayerFocus <- { held = false };

function playerFocused() {
    local id = getFocusNpc();
    return playersIs(id) && id != heroId ? playersGet(id) : null;
}

function playerFocusBlocked() {
    return Ui.isOpen()
        || NpcbEditor.visible
        || NpcbCam.on
        || chatInputIsOpen()
        || isConsoleOpen()
        || isPlayerDead(heroId) != false;
}

function playerFocusUsesHands() {
    return getPlayerWeaponMode(heroId) != WEAPONMODE_NONE || playerUsesMob();
}

function playerFocusMeet(person) {
    if (!person.identified()) {
        Ui.toast(tr("You do not recognise this person yet."));
        return;
    }

    Ui.open("player.meet", person);
    Ui.holdKey(PlayerFocusKey);
}

addEventHandler("onKeyDown", function(key) {
    if (key != PlayerFocusKey || PlayerFocus.held) {
        return;
    }

    PlayerFocus.held = true;
    if (rideLocal()) {
        // With a weapon out the same key aims and strikes.
        if (!playerFocusBlocked() && !rideArmed(heroId)) CSharpProtocol.send(NpcTalkMessage(true));
        return;
    }
    if (playerFocusBlocked() || playerFocusUsesHands()) {
        return;
    }

    if (rescueStart()) {
        return;
    }

    if (lifePlaceUse()) {
        return;
    }

    local person = playerFocused();
    if (person != null) {
        playerFocusMeet(person);
        return;
    }

    if (npcFocused()) {
        CSharpProtocol.send(NpcTalkMessage(true));
    }
});

addEventHandler("onKeyUp", function(key) {
    if (key == PlayerFocusKey) {
        PlayerFocus.held = false;
    }
});
