const HORSE = 100;
const WOLF = 101;

FakeRide <- { overlays = {}, played = [], animations = {}, asked = [], blocked = {}, drawn = [], hidden = 0, weapon = null, blade = null, skill = {}, controls = false, dead = {} };
foreach (i, name in ["W", "Q", "E", "S", "D", "SPACE"]) {
    if (!(("KEY_" + name) in getroottable())) {
        getroottable()["KEY_" + name] <- 700 + i;
    }
}

setPlayerAngle <- function(id, angle, smooth = false) {};
setPlayerPosition <- function(id, x, y, z) {};
getPlayerAngle <- @(id) 0.0;
getPlayerOverlays <- @(id) id in FakeRide.overlays ? FakeRide.overlays[id] : [];
applyPlayerOverlay <- function(id, overlay) {
    if (!(id in FakeRide.overlays)) {
        FakeRide.overlays[id] <- [];
    }
    FakeRide.overlays[id].append(overlay);
};
removePlayerOverlay <- function(id, overlay) {
    local list = FakeRide.overlays[id];
    list.remove(list.find(overlay));
};
getPlayerAni <- @(id) id in FakeRide.animations ? FakeRide.animations[id] : null;
playAni <- function(id, animation) {
    FakeRide.played.append(id + ":" + animation);
    FakeRide.animations[id] <- animation;
};
isPlayerDead <- @(id) id in FakeRide.dead;
getPlayerMeleeWeapon <- @(id) FakeRide.blade == null ? null : { instance = "ITMW_TEST", flags = FakeRide.blade };
getPlayerSkillWeapon <- @(id, kind) kind in FakeRide.skill ? FakeRide.skill[kind] : 0;
getPlayerRangedWeapon <- @(id) FakeRide.weapon == null ? null : { instance = FakeRide.weapon };
drawWeaponQueued <- function(id, mode) { FakeRide.drawn.append(mode); };
removeWeaponQueued <- function(id) { FakeRide.hidden++; };
disableLogicalKey <- function(key, isDisabled) { FakeRide.blocked[key] <- isDisabled; };
disableControls <- function(isDisabled) { FakeRide.controls = isDisabled; };
isControlsDisabled <- @() FakeRide.controls;
getPlayerPtr <- @(id) { ptr = id };

function placeBody(id, name) {
    FakeGame.people[id] <- { name = name, color = [255, 255, 255], near = true, position = { x = 0.0, y = 0.0, z = 0.0 } };
}

FakeSerial <- { ride = 0, side = 0 };

function rideState(motion, rider = heroId) {
    FakeSerial.ride++;
    CSharpProtocol.handlers[RideStateMessage]({ rider = rider, horse = HORSE, motion = motion, serial = FakeSerial.ride, side = FakeSerial.side });
    frame(200);
}

function asked() {
    return FakeRide.asked.len() == 0 ? null : FakeRide.asked.pop();
}

function played(id, clip) {
    return FakeRide.played.filter(@(i, entry) entry == id + ":" + clip).len();
}

function rides(clip) {
    FakeRide.animations[heroId] <- clip;
    frame(50);
    return FakeRide.animations[HORSE];
}

finish(function() {
    fire("onInit");
    fakePerson(heroId, "Ja");
    placeBody(heroId, "Ja");
    placeBody(HORSE, "Kon");
    placeBody(WOLF, "Wilk");
    local send = CSharpProtocol.send;
    CSharpProtocol.send = function(message) {
        if (typeof message == "table" && ("motion" in message || "hello" in message)) {
            FakeRide.asked.append(message);
        }
    };

    tap(KEY_2);
    frame(100);
    check("pieszo 2 zostaje dla gry", FakeRide.drawn.len() == 0);

    rideState(8);
    check("wsiada na stojaco", rideHasOverlay(heroId) && !rideHasOverlay(heroId, RideWeaponOverlay) && FakeRide.animations[heroId] == "T_DANCE_08");
    rideState(1);
    check("obie nakladki", rideHasOverlay(heroId) && rideHasOverlay(heroId, RideWeaponOverlay));
    check("jazda bez luku", FakeRide.controls && FakeRide.animations[heroId] == "T_DANCE_01" && FakeRide.animations[HORSE] == "S_MOUNT_IDLE");
    tap(KEY_2);
    frame(100);
    check("bez luku nic sie nie dzieje", FakeRide.drawn.len() == 0 && FakeRide.controls);
    FakeRide.weapon = "ITRW_CROSSBOW_L_01";
    tap(KEY_2);
    frame(100);
    check("kuszy nie wyjmuje", FakeRide.drawn.len() == 0);

    FakeRide.weapon = "ITRW_BOW_L_01";
    rideState(3);
    FakeRide.asked.clear();
    tap(KEY_2);
    frame(200);
    local ask = asked();
    check("najpierw staje kon", ask != null && ask.motion == 1 && FakeRide.drawn.len() == 0);
    rideState(1);
    check("potem luk", FakeRide.drawn.len() == 1 && FakeRide.drawn[0] == WEAPONMODE_BOW && !FakeRide.controls);
    check("wyjmuje na siedzaco", FakeRide.animations[heroId] == "S_RUN" && rideHasOverlay(heroId, RideWeaponOverlay));
    check("krok konia bez luku w reku", rides("S_RUNL") == "S_MOUNT_RUN" && rides("S_WALKL") == "S_MOUNT_WALK" && rides("S_RUN") == "S_MOUNT_IDLE");
    check("bez skokow i krokow w bok", FakeRide.blocked[GAME_SMOVE] && FakeRide.blocked[GAME_STRAFELEFT]);

    local dances = played(heroId, "T_DANCE_01");
    rides("T_RUN_2_BOW");
    FakeRide.animations[heroId] <- "T_DANCE_01";
    FakeGame.weapon = WEAPONMODE_BOW;
    frame(50);
    check("z lukiem siada w jego animacji", FakeRide.animations[heroId] == "S_BOWRUN");
    check("stoi z lukiem", rides("S_BOWRUN") == "S_MOUNT_IDLE");
    check("klus", rides("T_BOWRUN_2_BOWRUNL") == "S_MOUNT_RUN" && rides("S_BOWRUNL") == "S_MOUNT_RUN");
    check("step", rides("S_BOWWALKL") == "S_MOUNT_WALK");
    check("w tyl", rides("T_BOWJUMPB") == "S_MOUNT_BACKSTEP");
    check("celowanie", rides("S_BOWAIM") == "S_MOUNT_IDLE" && rides("T_BOWRELOAD") == "S_MOUNT_IDLE");
    local steps = played(HORSE, "S_MOUNT_IDLE");
    frame(400);
    check("krok konia nie zaczyna sie od nowa", played(HORSE, "S_MOUNT_IDLE") == steps);
    check("jazda nie przerywa strzalu", played(heroId, "T_DANCE_01") == dances && !FakeRide.controls);

    FakeRide.asked.clear();
    fire("onKeyDown", KEY_Q);
    fire("onKeyUp", KEY_Q);
    tap(KEY_LCONTROL);
    check("Ctrl i Q naleza do luku", asked() == null);
    tap(KEY_2);
    frame(50);
    check("drugie 2 zostaje dla gry", FakeRide.drawn.len() == 1);

    Fake.console = true;
    frame(50);
    check("konsola zabiera sterowanie", FakeRide.controls);
    Fake.console = false;
    frame(50);
    check("i oddaje", !FakeRide.controls);

    local list = [{ ptr = HORSE }, { ptr = WOLF }];
    local pointer = list[0];
    getPlayerPtr = @(id) id;
    fire("onFocusCollect", list);
    check("wlasny kon nie jest celem", list.len() == 1 && list[0].ptr == WOLF);

    FakeGame.weapon = WEAPONMODE_NONE;
    rides("T_BOW_2_RUN");
    check("chowa do konca", FakeRide.animations[heroId] == "T_BOW_2_RUN" && !FakeRide.controls);
    FakeRide.animations[heroId] <- "S_RUN";
    frame(250);
    check("wraca do jazdy", FakeRide.animations[heroId] == "T_DANCE_01" && FakeRide.controls && !FakeRide.blocked[GAME_SMOVE]);

    FakeGame.weapon = WEAPONMODE_FIST;
    frame(100);
    frame(100);
    check("piesci chowa raz", FakeRide.hidden == 1 && FakeRide.controls);
    FakeGame.weapon = WEAPONMODE_NONE;

    tap(KEY_2);
    frame(50);
    frame(1700);
    check("bez luku w reku sterowanie wraca", FakeRide.controls && FakeRide.animations[heroId] == "T_DANCE_01");

    // Swords and axes.
    FakeRide.blade = null;
    FakeRide.drawn.clear();
    rideState(1);
    tap(KEY_1);
    frame(100);
    check("bez broni bialej nic sie nie dzieje", FakeRide.drawn.len() == 0);
    FakeRide.blade = 1 << 14;
    tap(KEY_1);
    frame(100);
    check("miecz jednoreczny", FakeRide.drawn.len() == 1 && FakeRide.drawn[0] == WEAPONMODE_1HS && !FakeRide.controls);
    FakeRide.animations[heroId] <- "T_DANCE_01";
    FakeGame.weapon = WEAPONMODE_1HS;
    frame(50);
    check("z mieczem siada w jego animacji", FakeRide.animations[heroId] == "S_1HRUN" && FakeRide.hidden == 1);
    check("galop z mieczem", rides("S_1HRUNL") == "S_MOUNT_RUN" && rides("T_1HATTACKMOVE") == "S_MOUNT_RUN");
    check("cios na stojaco", rides("T_1HATTACKL") == "S_MOUNT_IDLE" && rides("S_1HATTACK") == "S_MOUNT_IDLE");
    check("odskok z mieczem", rides("T_1HPARADEJUMPB") == "S_MOUNT_BACKSTEP");
    rides("S_1HRUNL");
    frame(1500);
    check("tnie w prawo", rideHasOverlay(heroId, RideSideOverlays[0]) && !rideHasOverlay(heroId, RideSideOverlays[1]));
    local same = @(side) CSharpProtocol.handlers[RideStateMessage]({ rider = heroId, horse = HORSE, motion = 1, serial = FakeSerial.ride, side = side });
    fire("onMouseDown", MOUSE_BUTTONLEFT);
    same(1);
    frame(50);
    check("strona nie zmienia sie w trakcie ciosu", rideHasOverlay(heroId, RideSideOverlays[0]));
    frame(1500);
    check("potem tnie w lewo", rideHasOverlay(heroId, RideSideOverlays[1]) && !rideHasOverlay(heroId, RideSideOverlays[0]));
    FakeRide.asked.clear();
    tap(KEY_LCONTROL);
    check("Ctrl nalezy do miecza", asked() == null);
    FakeGame.weapon = WEAPONMODE_NONE;
    FakeRide.animations[heroId] <- "S_RUN";
    frame(1700);
    FakeRide.blade = 1 << 17;
    tap(KEY_1);
    frame(100);
    check("topor dwureczny", FakeRide.drawn.len() == 2 && FakeRide.drawn[1] == WEAPONMODE_2HS);
    frame(1700);

    // The training of the rider has to come after the saddle.
    rideState(9);
    FakeRide.overlays[heroId].append("HUMANS_1HST2.MDS");
    FakeRide.skill[WEAPON_1H] <- 60;
    rideState(1);
    local worn = FakeRide.overlays[heroId];
    check("siodlo przed wyszkoleniem", worn.find(RideWeaponOverlay) < worn.find("HUMANS_1HST2.MDS"));
    local length = worn.len();
    frame(400);
    check("nakladki zostaja na miejscu", FakeRide.overlays[heroId].len() == length);
    FakeRide.skill.clear();
    worn.remove(worn.find("HUMANS_1HST2.MDS"));

    FakeRide.asked.clear();
    rideState(3);
    fire("onKeyDown", KEY_SPACE);
    fire("onKeyUp", KEY_SPACE);
    ask = asked();
    check("spacja to skok", ask != null && ask.motion == RideJump);
    rideState(RideJump);
    check("skacza oboje", FakeRide.animations[heroId] == "T_PLUNDER" && FakeRide.animations[HORSE] == "S_MOUNT_JUMP" && rideHasOverlay(heroId, RideWeaponOverlay));
    FakeRide.asked.clear();
    fire("onKeyDown", KEY_SPACE);
    check("w powietrzu nie skacze drugi raz", asked() == null);
    rideState(3);
    check("po skoku znow galop", FakeRide.animations[heroId] == "T_DANCE_03" && FakeRide.animations[HORSE] == "S_MOUNT_RUN");
    rideState(1);
    FakeRide.asked.clear();
    tap(KEY_LCONTROL);
    ask = asked();
    check("Ctrl zsiada", ask != null && "hello" in ask);
    rideState(9);
    check("zsiada na stojaco", !rideHasOverlay(heroId, RideWeaponOverlay) && FakeRide.animations[heroId] == "T_DANCE_09");
    rideState(0);
    check("po zsiadaniu nic nie zostaje", FakeRide.overlays[heroId].len() == 0 && !FakeRide.controls && !rideLocal() && !RideWeapon.blocked);
    list = [{ ptr = HORSE }];
    fire("onFocusCollect", list);
    check("pieszo kon znow jest widoczny", list.len() == 1);

    FakeRide.animations[WOLF] <- "S_RUN";
    rideState(1, WOLF);
    local others = played(WOLF, "T_DANCE_01");
    FakeRide.animations[WOLF] <- "S_BOWRUNL";
    frame(400);
    check("cudzy jezdziec z lukiem", others == 1 && played(WOLF, "T_DANCE_01") == 1 && FakeRide.animations[HORSE] == "S_MOUNT_RUN");
    CSharpProtocol.send = send;
});
