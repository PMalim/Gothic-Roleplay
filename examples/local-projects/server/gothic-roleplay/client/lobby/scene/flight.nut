// The camera flies over the world behind the login window.
LobbyFlight <- {
    speed = 1100.0,
    ahead = 4500.0,
    tilt = 11.0,
    startedAt = null,
};

function lobbyFlightAt(distance) {
    local count = LobbyFlightPath.len();
    local position = distance / LobbyFlightStep;
    local index = floor(position).tointeger();
    local t = position - index;

    local a = LobbyFlightPath[(index + count - 1) % count];
    local b = LobbyFlightPath[index % count];
    local c = LobbyFlightPath[(index + 1) % count];
    local d = LobbyFlightPath[(index + 2) % count];

    local point = [];
    for (local i = 0; i < 3; i++) {
        local bend = 2.0 * a[i] - 5.0 * b[i] + 4.0 * c[i] - d[i];
        local twist = 3.0 * b[i] - a[i] - 3.0 * c[i] + d[i];
        point.append(0.5 * (2.0 * b[i] + (c[i] - a[i]) * t + bend * t * t + twist * t * t * t));
    }

    return { x = point[0], y = point[1], z = point[2] };
}

function lobbyFlightFrame() {
    local tick = getTickCount();
    if (LobbyFlight.startedAt == null) {
        LobbyFlight.startedAt = tick;
    }

    // Counted within one round, so that a long wait does not lose the precision of floats.
    local round = (LobbyFlightPath.len() * LobbyFlightStep / LobbyFlight.speed * 1000.0).tointeger();
    local distance = ((tick - LobbyFlight.startedAt) % round) * LobbyFlight.speed / 1000.0;
    local here = lobbyFlightAt(distance);
    local there = lobbyFlightAt(distance + LobbyFlight.ahead);

    local dx = there.x - here.x;
    local dz = there.z - here.z;
    local yaw = atan2(dx, dz) * 180.0 / PI;
    local climb = atan2(there.y - here.y, sqrt(dx * dx + dz * dz)) * 180.0 / PI;

    Camera.setPosition(here.x, here.y, here.z);
    Camera.setRotation(LobbyFlight.tilt - climb * 0.6, yaw < 0.0 ? yaw + 360.0 : yaw, 0.0);
}
