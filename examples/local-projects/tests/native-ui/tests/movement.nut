// A runner whose body the test moves: wall = true means that the run animation plays, but nothing happens.
FakeRunner <- {
    id = 9,
    x = 0.0,
    z = 0.0,
    wall = true,
    sideways = false,
    angle = 0.0,
    angles = [],
    jumps = 0,
    mode = 0,
};

FakeGoal <- { id = 11, x = 0.0, z = 1000.0 };

getPlayerPosition <- function(id) {
    if (id == FakeRunner.id) {
        return { x = FakeRunner.x, y = 0.0, z = FakeRunner.z };
    }

    return { x = FakeGoal.x, y = 0.0, z = FakeGoal.z };
};

getVectorAngle <- function(x1, z1, x2, z2) {
    local angle = atan2(x2 - x1, z2 - z1) * 180.0 / PI;
    return angle < 0.0 ? angle + 360.0 : angle;
};

isPlayerCreated <- @(id) true;
isNpcHosted <- @(id) true;
stopAni <- @(id, animation) null;
getPlayerWeaponMode <- @(id) FakeRunner.mode;

setPlayerAngle <- function(id, angle, ...) {
    FakeRunner.angle = angle;
    FakeRunner.angles.append(angle);
};

setPlayerPosition <- function(id, x, y, z) {
    FakeRunner.jumps++;
    FakeRunner.x = x;
    FakeRunner.z = z;
};

function straight(angle) {
    return angle < 20.0 || angle > 340.0;
}

function run(action, milliseconds) {
    for (local passed = 0; passed < milliseconds; passed += 50) {
        Fake.now += 50;
        if (action.onUpdate(FakeRunner.id)) {
            return true;
        }

        if (!FakeRunner.wall || (FakeRunner.sideways && !straight(FakeRunner.angle))) {
            local radians = FakeRunner.angle * PI / 180.0;
            FakeRunner.x += sin(radians) * 20.0;
            FakeRunner.z += cos(radians) * 20.0;
        }

        if (fabs(FakeRunner.x) > 150.0) {
            FakeRunner.wall = false;
        }
    }

    return false;
}

getPlayerAngle <- @(id) FakeRunner.angle;
getPlayerInstance <- @(id) "PC_HERO";

function runTurn(action) {
    for (local passed = 0; passed < 3000; passed += 50) {
        Fake.now += 50;
        if (action.onUpdate(FakeRunner.id)) {
            return true;
        }
    }

    return false;
}

FakeFight <- { goalAni = "S_1HRUN", ani = "", modes = {}, safe = true };

function startGuard(chance, modes) {
    FakeRunner.x = 0.0;
    FakeRunner.z = 800.0;
    FakeRunner.angle = 0.0;
    FakeFight.goalAni = "S_1HRUN";
    FakeFight.ani = "";
    FakeFight.modes = modes;
    FakeFight.safe = true;
    FakeWorker.played.clear();
    local guard = BtGuardAction(FakeGoal.id, 350.0, 1000, chance);
    check("garda rusza", guard.onInit(FakeRunner.id));
    return guard;
}

function runGuard(action, milliseconds) {
    for (local passed = 0; passed < milliseconds; passed += 50) {
        Fake.now += 50;
        if (action.onUpdate(FakeRunner.id)) {
            return true;
        }
    }

    return false;
}

function playedLike(text) {
    return FakeWorker.played.filter(@(i, animation) animation.find(text) != null).len();
}

function start(action, sideways) {
    FakeRunner.x = 0.0;
    FakeRunner.z = 0.0;
    FakeRunner.wall = true;
    FakeRunner.sideways = sideways;
    FakeRunner.angles.clear();
    FakeRunner.jumps = 0;
    NpcbHop.clear();
    check("akcja rusza", action.onInit(FakeRunner.id));
    return action;
}

function checkGuard() {
    npcbStepIsSafe = @(position, dx, dz, length) FakeFight.safe;
    getPlayerAni <- @(id) id == FakeGoal.id ? FakeFight.goalAni : FakeFight.ani;
    getPlayerWeaponMode = @(id) id in FakeFight.modes ? FakeFight.modes[id] : 0;
    playAni = function(id, animation) {
        FakeWorker.played.append(animation);
        FakeFight.ani = animation;
    };
    getPlayerAngle = @(id) id == FakeGoal.id ? 180.0 : FakeRunner.angle;

    local swords = { [FakeRunner.id] = 3, [FakeGoal.id] = 3 };
    local guard = startGuard(100, swords);
    guard.side = 1;
    check("garda krazy", !runGuard(guard, 300) && playedLike("T_1HRUNSTRAFER") == 1);
    check("garda konczy sie po czasie", runGuard(guard, 1000) && guard.result && FakeFight.ani == "S_1HRUN");

    guard = startGuard(100, swords);
    FakeFight.goalAni = "S_1HATTACK";
    check("odpowiada na zamach", !runGuard(guard, 300) && playedLike("PARADE_0") + playedLike("JUMPB") == 1);
    check("po uniku wolny", runGuard(guard, 1200) && guard.result);

    guard = startGuard(0, swords);
    FakeFight.goalAni = "S_1HATTACK";
    runGuard(guard, 900);
    check("bez refleksu nie unika", playedLike("PARADE_0") + playedLike("JUMPB") == 0);

    guard = startGuard(100, { [FakeRunner.id] = 1, [FakeGoal.id] = 3 });
    FakeFight.goalAni = "S_1HATTACK";
    runGuard(guard, 300);
    check("piesciami nie zaslania sie przed mieczem", playedLike("T_FISTJUMPB") == 1);

    guard = startGuard(100, { [FakeRunner.id] = 1, [FakeGoal.id] = 3 });
    guard.side = 1;
    FakeFight.safe = false;
    FakeFight.goalAni = "S_1HATTACK";
    runGuard(guard, 600);
    check("nie skacze w sciane ani w przepasc", playedLike("JUMPB") == 0 && guard.side == 0);

    guard = startGuard(0, swords);
    FakeRunner.z = 0.0;
    check("cel odszedl", runGuard(guard, 50) && guard.result);
}

finish(function() {
    local chase = start(BtChaseAction(FakeGoal.id, 150.0, 0, 12000), false);
    check("poscig przy scianie konczy sie porazka", run(chase, 11000) && !chase.result && chase.why == "zablokowany");
    check("poscig nie przestawia postaci", FakeRunner.jumps == 0 && FakeRunner.x == 0.0 && FakeRunner.z == 0.0);
    check("probuje z lewej i z prawej",
        FakeRunner.angles.filter(@(i, angle) angle > 20.0 && angle < 180.0).len() > 0
        && FakeRunner.angles.filter(@(i, angle) angle > 180.0 && angle < 340.0).len() > 0);

    chase = start(BtChaseAction(FakeGoal.id, 150.0, 0, 12000), true);
    check("poscig obchodzi przeszkode", run(chase, 11000) && chase.result);
    check("obejscie bez przestawiania", FakeRunner.jumps == 0);

    local walk = start(BtGotoAction(0.0, 0.0, 1000.0, 100.0, 0, 20000), false);
    check("marsz bez zgody nie przeskakuje", run(walk, 5000) && !walk.result && FakeRunner.jumps == 0);

    walk = start(BtGotoAction(0.0, 0.0, 1000.0, 100.0, 4, 20000), false);
    run(walk, 5000);
    check("marsz ze zgoda przeskakuje", FakeRunner.jumps > 0);

    FakeRunner.x = 0.0;
    FakeRunner.z = 0.0;
    FakeRunner.angle = 0.0;
    FakeRunner.angles.clear();
    FakeWorker.played.clear();
    local turn = BtTurnAction(1000.0, 0.0);
    check("obrot rusza", turn.onInit(FakeRunner.id));
    check("obrot krokiem w prawo", FakeWorker.played.len() == 1 && FakeWorker.played[0] == "T_RUNTURNR");
    check("obrot konczy sie", runTurn(turn) && turn.getResult(FakeRunner.id));
    check("obrot stopniowo", FakeRunner.angles.len() > 3 && FakeRunner.angles[0] < 30.0);
    check("obrot do celu", fabs(FakeRunner.angle - 90.0) < 1.0);

    FakeRunner.angle = 350.0;
    turn = BtTurnAction(100.0, 1000.0);
    turn.onInit(FakeRunner.id);
    check("maly obrot bez kroku i krotsza droga", FakeWorker.played.len() == 1 && runTurn(turn) && FakeRunner.angle > 350.0 && FakeRunner.angle < 370.0);

    checkGuard();
});
