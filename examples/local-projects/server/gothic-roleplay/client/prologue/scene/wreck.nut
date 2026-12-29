// An overturned coach. The game has no coach, so it is made of a cart and two carved wardrobes standing back to back.
PrologueCoachParts <- [
    { model = "NW_CITY_CART_01.3DS", place = [0.0, 0.0, 0.0], turn = { right = [1.0, 0.0, 0.0], up = [0.0, 1.0, 0.0], at = [0.0, 0.0, 1.0] } },
    { model = "NW_CITY_CUPBOARD_RICH_01.3DS", place = [46.0, 118.0, -20.0], turn = { right = [0.0, 1.0, 0.0], up = [0.0, 0.0, -1.0], at = [-1.0, 0.0, 0.0] } },
    { model = "NW_CITY_CUPBOARD_RICH_01.3DS", place = [-46.0, 118.0, -20.0], turn = { right = [0.0, 1.0, 0.0], up = [0.0, 0.0, 1.0], at = [1.0, 0.0, 0.0] } },
];

PrologueCoachTurn <- { yaw = 78.0, roll = 102.0, lift = 92.0 };

// Luggage around it: x and z from the coach, height of its middle above the ground.
PrologueLuggage <- [
    { model = "NW_HARBOUR_CRATEBROKEN_01.3DS", x = 330.0, z = 190.0, lift = 42.0, yaw = 20.0, roll = 12.0 },
    { model = "OC_SAECKE_01.3DS", x = 250.0, z = -170.0, lift = 38.0, yaw = 140.0, roll = 0.0 },
    { model = "OC_BARREL_V1_DESTROYED.3DS", x = 430.0, z = 20.0, lift = 32.0, yaw = 50.0, roll = 90.0 },
    { model = "NW_CITY_DECO_WHEEL_01.3DS", x = -60.0, z = 330.0, lift = 10.0, yaw = 30.0, roll = 0.0, isFlat = true },
    { model = "OC_LOB_PLANKBROKEN_SMALL.3DS", x = 120.0, z = 260.0, lift = 14.0, yaw = 70.0, roll = 88.0 },
    { model = "OC_LOB_PLANKBROKEN_SMALL2.3DS", x = -160.0, z = -260.0, lift = 14.0, yaw = 160.0, roll = 86.0 },
];

class PrologueWreck {
    vobs = null;

    constructor() {
        vobs = [];
        coach();
        foreach (thing in PrologueLuggage) {
            local x = PrologueWreckAt.x + thing.x;
            local z = PrologueWreckAt.z + thing.z;
            local turn = prologueTurn(thing.yaw, thing.roll);
            if ("isFlat" in thing) {
                turn = prologueJoin(turn, { right = [1.0, 0.0, 0.0], up = [0.0, 0.0, 1.0], at = [0.0, -1.0, 0.0] });
            }

            // The road falls to the west and the measured height is the one under the coach.
            put(thing.model, x, prologueGround(x, z, PrologueWreckAt.y + thing.x * 0.07) + thing.lift, z, turn);
        }
    }

    function coach() {
        local place = PrologueWreckAt;
        local whole = prologueTurn(PrologueCoachTurn.yaw, PrologueCoachTurn.roll);
        local height = prologueGround(place.x, place.z, place.y) + PrologueCoachTurn.lift;
        foreach (part in PrologueCoachParts) {
            local shift = prologueApply(whole, part.place);
            put(part.model, place.x + shift[0], height + shift[1], place.z + shift[2], prologueJoin(whole, part.turn));
        }
    }

    function put(model, x, y, z, turn) {
        local vob = Vob(model);
        vobs.append(vob);
        vob.cdStatic = false;
        vob.cdDynamic = false;
        vob.addToWorld();

        local matrix = vob.matrix;
        matrix.setRightVector(prologueVector(turn.right));
        matrix.setUpVector(prologueVector(turn.up));
        matrix.setAtVector(prologueVector(turn.at));
        // Moving it also makes the game notice the new rotation.
        vob.setPosition(x, y, z);
    }

    function leave() {
        foreach (vob in vobs) {
            vob.removeFromWorld();
        }

        vobs.clear();
    }
}
