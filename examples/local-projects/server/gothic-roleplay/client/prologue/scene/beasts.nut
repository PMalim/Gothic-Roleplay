// A werewolf of the scene.
class PrologueBeast extends PrologueActor {
    dead = false;
    eating = false;

    constructor(place, pose) {
        base.constructor("", place.name);
        stand(place.x, place.z, PrologueWreckAt.y + (place.x - PrologueWreckAt.x) * 0.07, place.angle);
        hold(pose);
    }

    function roar(now) {
        if (!dead) {
            once("T_LAB_ROAR", 2400, now);
        }
    }

    function face(x, z) {
        local here = getPlayerPosition(id);
        if (!dead && here != null) {
            setPlayerAngle(id, prologueYaw(x - here.x, z - here.z), false);
        }
    }

    // Only the animation dies. The body has nothing to respawn or to drop.
    function die(now) {
        if (dead) {
            return;
        }

        dead = true;
        once("T_DEAD", 1100, now);
        hold("S_DEAD");
    }
}
