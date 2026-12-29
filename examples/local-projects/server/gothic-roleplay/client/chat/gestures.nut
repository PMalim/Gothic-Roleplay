// The hero moves the hands while the player is typing.
ChatGestures <- {
    pause = 2500,
    retry = 300,
    nextAt = 0,
};

function chatCanGesture() {
    return !rideLocal() && isPlayerDead(heroId) == false
        && isPlayerUnconscious(heroId) == false
        && getPlayerWeaponMode(heroId) == WEAPONMODE_NONE
        && getPlayerWaterLevel(heroId) == 0
        && !playerUsesMob();
}

function chatIsGesturing() {
    local animation = getPlayerAni(heroId);
    return animation != null && animation.toupper().find("DIALOGGESTURE") != null;
}

function chatGesturesStart(now) {
    ChatGestures.nextAt = now;
    chatGesturesUpdate(now);
}

function chatGesturesUpdate(now) {
    if (now < ChatGestures.nextAt) {
        return;
    }

    if (!chatCanGesture() || chatIsGesturing()) {
        ChatGestures.nextAt = now + ChatGestures.retry;
        return;
    }

    playGesticulation(heroId);
    ChatGestures.nextAt = now + ChatGestures.pause;
}
