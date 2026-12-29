// Things that stand in the world only because the server says so: a notice board, a chest.
LifePropSearch <- 150.0;

LifeProps <- { vobs = [] };

function lifePropsClear() {
    foreach (vob in LifeProps.vobs) {
        vob.removeFromWorld();
    }

    LifeProps.vobs.clear();
}

function lifePropTurn(matrix, angle) {
    matrix.setRightVector(Vec3(cos(angle), 0.0, -sin(angle)));
    matrix.setUpVector(Vec3(0.0, 1.0, 0.0));
    matrix.setAtVector(Vec3(sin(angle), 0.0, cos(angle)));
}

function lifePropAdd(place) {
    local vob = Vob(place.model);
    LifeProps.vobs.append(vob);
    vob.addToWorld();
    lifePropTurn(vob.matrix, place.angle * PI / 180.0);

    // The measured height can be a little off, so the bottom of the model goes to the ground.
    local ground = npcbGroundY(place.x.tofloat(), place.y + LifePropSearch, place.z.tofloat(), LifePropSearch * 2.0);
    local height = ground != null ? ground : place.y.tofloat();
    vob.setPosition(place.x, height, place.z);
    vob.setPosition(place.x, height + (height - vob.bbox3dWorld.mins.y), place.z);
}
