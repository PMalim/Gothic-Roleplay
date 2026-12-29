// Numbers of the movement and what is remembered about NPCs.
NpcbAi <- {
    prefix = {
        [0] = "",
        [1] = "FIST",
        [2] = "1H",
        [3] = "1H",
        [4] = "2H",
        [5] = "BOW",
        [6] = "CBOW",
        [7] = "MAG",
    },
    eye = 90.0,
    stuckMs = 700,
    stuckDistance = 25.0,
    stuckChecks = 2,
    detourMillis = 700,
    detourAngle = 65.0,
    detourTries = 3,
    hopHeight = 70.0,
    hopForward = 90.0,
    hopMillis = 420,
    hopTries = 2,
    hopRadius = 120.0,
    hopForget = 6000,
    hopWall = 120.0,
    hopClimb = 110.0,
    hopDrop = 250.0,
    waypointReached = 120.0,
    shortcutMs = 250,
    turnRate = 540.0,
    standDelay = 300,
    maxRoute = 64,
    rayFlags =
        TRACERAY_STAT_POLY
        | TRACERAY_POLY_IGNORE_TRANSP
        | TRACERAY_VOB_BBOX
        | TRACERAY_VOB_IGNORE_NO_CD_DYN
        | TRACERAY_VOB_IGNORE_CHARACTER,
};

NpcbActions <- {};
NpcbHop <- {};
NpcbLoop <- {};
NpcbStand <- {};
NpcbStuck <- {};
