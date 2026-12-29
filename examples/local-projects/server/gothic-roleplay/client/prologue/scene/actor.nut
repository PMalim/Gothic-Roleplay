// A creature that only this client sees. It has no will of its own: it holds the animation it was told to hold.
class PrologueActor {
    id = null;
    pose = "";
    freeAt = 0;
    askedAt = 0;

    constructor(name, instance) {
        id = createNpc(name);
        spawnNpc(id, instance);
        setPlayerCollision(id, false);
        enablePlayerInterpolation(id, false);
    }

    function stand(x, z, height, angle) {
        setPlayerPosition(id, x, prologueGround(x, z, height) + 100.0, z);
        setPlayerAngle(id, angle, false);
        setPlayerOnFloor(id);
    }

    function hold(animation) {
        if (pose != animation) {
            pose = animation;
            askedAt = 0;
        }
    }

    // Played one time; afterwards the held one returns.
    function once(animation, time, now) {
        playAni(id, animation);
        freeAt = now + time;
        askedAt = 0;
    }

    // Leaves the body to the game for a while.
    function rest(time, now) {
        freeAt = now + time;
        askedAt = 0;
    }

    function update(now) {
        if (pose == "" || now < freeAt || now < askedAt) {
            return;
        }

        askedAt = now + 180;
        local current = getPlayerAni(id);
        if (current == null || current.toupper() != pose) {
            playAni(id, pose);
        }
    }

    function leave() {
        if (id != null) {
            destroyNpc(id);
            id = null;
        }
    }
}
