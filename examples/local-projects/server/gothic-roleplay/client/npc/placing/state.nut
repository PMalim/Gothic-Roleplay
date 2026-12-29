// Placing in the editor: a preview under the cursor or the held object, with a ring that turns it.
NPCB_PLACE_FOLLOW <- 1; // the preview goes with the cursor, a click places it
NPCB_PLACE_HOLD <- 2; // an object that already stands there: the ring turns it
NPCB_PLACE_REACH <- 12000.0;
NPCB_PLACE_ANIMAL <- 3; // besides BUILT_THING, BUILT_MOB and BUILT_EFFECT
NPCB_PLACE_ALPHA <- 0.65;

NpcbPlace <- {
    mode = 0,
    what = "",
    kind = 0,
    model = "",
    // x, y, z: the point on the ground; lift: how far above it the object stands.
    x = 0.0,
    y = 0.0,
    z = 0.0,
    lift = 0.0,
    yaw = 0.0,
    pitch = 0.0,
    roll = 0.0,
    scale = 1.0,
    count = 1,
    spread = 0.0,
    ghost = null,
    bottom = 0.0,
    radius = 80.0,
    isKnown = false,
    isGrabbed = false,
    isTurned = false,
    grabYaw = 0.0,
    grabAngle = 0.0,
    isHot = false,
    // Where the cursor is on the screen; null: it has not been over the world yet.
    cursor = null,
};
