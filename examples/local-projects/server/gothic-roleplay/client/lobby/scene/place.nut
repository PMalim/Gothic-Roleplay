// Where the character stands while it is chosen or made: a clear bank of a lake under waterfalls, without plants in front.
// The camera looks from in front of the character, so the angle also decides what is seen behind it.
LobbyPlace <- {
    x = 41750.0,
    z = -26650.0,
    floor = 2879.7,
    angle = 350.0,
    // From the feet to the middle of a body of normal height.
    middle = 100.0,
    near = 1000.0,
    isLeaving = false,
};

// From "Play" on, the server decides where the player is.
function lobbyPlaceLeave(on) {
    LobbyPlace.isLeaving = on;
}

function lobbyPlaceIsNear() {
    local at = getPlayerPosition(heroId);
    if (at == null) {
        return false;
    }

    local dx = at.x - LobbyPlace.x;
    local dz = at.z - LobbyPlace.z;
    return dx * dx + dz * dz < LobbyPlace.near * LobbyPlace.near;
}

// Every frame starts from the same point, so gravity, the slope and a change of the height never move the character.
function lobbyPlaceHold(height) {
    if (LobbyPlace.isLeaving && !lobbyPlaceIsNear()) {
        return;
    }

    local body = getPlayerPtr(heroId);
    if (body != null) {
        Vob(body).physicsEnabled = false;
    }

    setPlayerPosition(heroId, LobbyPlace.x, LobbyPlace.floor + LobbyPlace.middle * height, LobbyPlace.z);
}
