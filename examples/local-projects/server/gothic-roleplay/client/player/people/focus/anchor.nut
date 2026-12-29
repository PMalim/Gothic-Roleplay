// The point above the head where the plate hangs.
FocusAnchorAbove <- 14.0;
FocusAnchorDefault <- 100.0;
FocusAnchorTallest <- 700.0;
FocusAnchorRange <- 10000.0;

// From the middle of a body to the top of its head (cm).
function focusTopOf(target) {
    local position = getPlayerPosition(target);
    local body = getPlayerPtr(target);
    if (position == null || body == null) {
        return FocusAnchorDefault;
    }

    local top = Npc(body).bbox3dWorld.maxs.y - position.y;
    return top > 0.0 && top < FocusAnchorTallest ? top : FocusAnchorDefault;
}

class FocusAnchor {
    projector = null;
    id = null;
    height = 0.0;
    seen = false;
    onMove = null;

    constructor(moved) {
        onMove = moved;
        projector = Projector3d(0.0, 0.0, 0.0, FocusAnchorRange);
        projector.onVisibilityChange = visibilityChanged.bindenv(this);
        projector.onUpdate = moveTo.bindenv(this);
    }

    function visibilityChanged(visible) {
        seen = visible;
    }

    function moveTo(position, distance) {
        onMove(position.x.tointeger(), position.y.tointeger());
    }

    function attach(target) {
        if (target == null || target < 0) {
            id = null;
            attachToThing();
            return;
        }

        if (target != id) {
            id = target;
            height = focusTopOf(target);
        }

        follow();
    }

    function attachToThing() {
        local vob = getFocusVob();
        if (vob == null) {
            return;
        }

        local box = Vob(vob).bbox3dWorld;
        projector.position.set(
            (box.mins.x + box.maxs.x) / 2.0,
            box.maxs.y + FocusAnchorAbove,
            (box.mins.z + box.maxs.z) / 2.0
        );
    }

    function follow() {
        if (id == null) {
            return;
        }

        local position = isPlayerCreated(id) ? getPlayerPosition(id) : null;
        if (position != null) {
            projector.position.set(position.x, position.y + height + FocusAnchorAbove, position.z);
        }
    }
}
