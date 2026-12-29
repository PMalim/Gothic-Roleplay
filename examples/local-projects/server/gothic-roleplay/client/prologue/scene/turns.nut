// Rotations written as the three sides of a thing: right, up and at. This way nothing depends on the order of angles.
function prologueTurn(yaw, roll) {
    local a = yaw * PI / 180.0;
    local b = roll * PI / 180.0;
    local right = [cos(a), 0.0, -sin(a)];
    return {
        right = [right[0] * cos(b), sin(b), right[2] * cos(b)],
        up = [-right[0] * sin(b), cos(b), -right[2] * sin(b)],
        at = [sin(a), 0.0, cos(a)],
    };
}

function prologueApply(turn, vector) {
    local result = [];
    for (local i = 0; i < 3; i++) {
        result.append(turn.right[i] * vector[0] + turn.up[i] * vector[1] + turn.at[i] * vector[2]);
    }

    return result;
}

// First the inner rotation, then the outer one.
function prologueJoin(outer, inner) {
    return {
        right = prologueApply(outer, inner.right),
        up = prologueApply(outer, inner.up),
        at = prologueApply(outer, inner.at),
    };
}

function prologueVector(values) {
    return Vec3(values[0], values[1], values[2]);
}
