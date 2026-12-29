// A paladin in the saddle. The place comes from the track, so the animations of both only have to fit the speed.
ProloguePaladins <- [
    { horse = "LAB_HORSE_WHITE", armor = "ITAR_PAL_H", head = "HUM_HEAD_BALD", skin = 1, face = 75, aside = 0.0, start = 900.0 },
    { horse = "LAB_HORSE_GREY", armor = "ITAR_PAL_M", head = "HUM_HEAD_PONY", skin = 1, face = 62, aside = 150.0, start = 480.0 },
    { horse = "LAB_HORSE_CHESTNUT", armor = "ITAR_PAL_M", head = "HUM_HEAD_FIGHTER", skin = 1, face = 90, aside = -150.0, start = 60.0 },
];

ProloguePaladinSword <- "ITMW_2H_PAL_SWORD";

PrologueGallop <- 1150.0;
PrologueCanter <- 560.0;
PrologueHorseLift <- 35.37;
// From the ground to the middle of a human; measured at the start, this is for when measuring fails.
PrologueHumanLift <- 96.0;

class PrologueRider {
    man = null;
    horse = null;
    track = null;
    aside = 0.0;
    fork = 0.0;
    distance = 0.0;
    speed = 0.0;
    cruise = 0.0;
    armed = false;
    sword = null;
    lift = PrologueHumanLift;

    constructor(index, name) {
        local look = ProloguePaladins[index];
        aside = look.aside;
        horse = PrologueActor("", look.horse);
        man = PrologueActor(name, "PC_HERO");
        setPlayerVisual(man.id, "HUM_BODY_NAKED0", look.skin, look.head, look.face);
        // The game refuses the sword of a paladin to anybody weaker.
        setPlayerStrength(man.id, 200);
        setPlayerDexterity(man.id, 200);
        wear(look.armor);
        wear(ProloguePaladinSword);
        sword = PrologueSword(man.id);

        track = PrologueTrack(clone PrologueRoad);
        fork = track.length;
        distance = look.start;
        measure();
        foreach (overlay in [RideOverlay, RideWeaponOverlay, RideSideOverlays[0]]) {
            applyPlayerOverlay(man.id, overlay);
        }

        local road = clone PrologueRoad;
        road.extend(PrologueWays[index]);
        track = PrologueTrack(road);
        place();
    }

    function wear(instance) {
        local item = Item(instance);
        giveItem(man.id, item, 1);
        equipItem(man.id, item);
    }

    function measure() {
        local point = track.at(distance, aside);
        local ground = prologueGround(point.x, point.z, point.y);
        man.stand(point.x, point.z, point.y, point.angle);
        local here = getPlayerPosition(man.id);
        if (here != null && here.y - ground > 70.0 && here.y - ground < 125.0) {
            lift = here.y - ground;
        }
    }

    function ride(pace) {
        cruise = pace;
    }

    function follow(points, pace) {
        track = PrologueTrack(points);
        aside = 0.0;
        distance = 0.0;
        cruise = pace;
    }

    // Straight to the end of the way, for a scene that was skipped.
    function finish() {
        distance = track.length;
        speed = 0.0;
        cruise = 0.0;
        place();
    }

    function draw(on, now) {
        if (armed == on) {
            return;
        }

        armed = on;
        if (on) {
            sword.draw(now);
            man.rest(PrologueDrawTime, now);
        } else if (!sword.sheathe()) {
            wear(ProloguePaladinSword);
        }
    }

    function strike(now) {
        man.once("T_2HATTACKMOVE", 900, now);
    }

    function isThere() {
        return track.length - distance < 5.0;
    }

    function advance(seconds) {
        local left = track.length - distance;
        // Slows down so as to stop exactly at the end.
        local wanted = uiMin(cruise, sqrt(2.0 * 700.0 * uiMax(0.0, left)));
        speed += uiClamp(wanted - speed, -2600.0 * seconds, 900.0 * seconds);
        distance = uiMin(track.length, distance + speed * seconds);

        if (isThere()) {
            speed = 0.0;
            cruise = 0.0;
        }
    }

    // The files of the horse and of the rider number the gaits in the same way.
    function gait() {
        return speed > 800.0 ? 4 : speed > 300.0 ? 3 : speed > 25.0 ? 2 : 1;
    }

    // Two of them ride beside the middle of the road, until the ways part.
    function sideNow() {
        return aside * uiClamp((fork - distance) / 900.0, 0.0, 1.0);
    }

    function spot() {
        local point = track.at(distance, sideNow());
        point.y = prologueGround(point.x, point.z, point.y) + lift;
        return point;
    }

    function place() {
        local point = spot();
        setPlayerAngle(man.id, point.angle, false);
        setPlayerPosition(man.id, point.x, point.y, point.z);
        setPlayerAngle(horse.id, point.angle, false);
        setPlayerPosition(horse.id, point.x, point.y + PrologueHorseLift, point.z);
    }

    function animate(now) {
        local step = gait();
        horse.hold("S_MOUNT_" + RideClips[step]);
        man.hold(!armed ? rideHumanClip(step) : step > 2 ? "S_2HRUNL" : step == 2 ? "S_2HWALKL" : "S_2HRUN");
        horse.update(now);
        man.update(now);
    }

    function update(now, seconds) {
        if (cruise > 0.0 || speed > 0.0) {
            advance(seconds);
        }

        place();
        if (armed) {
            sword.keep(now);
        }

        animate(now);
    }

    function leave() {
        man.leave();
        horse.leave();
    }
}
