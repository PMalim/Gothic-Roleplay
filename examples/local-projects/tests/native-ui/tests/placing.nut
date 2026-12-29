// F4: the preview under the cursor, the ring that turns it and coming back to the ground.
Vob <- FakeBuiltVob;
MobInter <- FakeBuiltMob;
Calls <- [];
NpcbEditor <- { visible = false, browser = { function call(name, ...) { Calls.append([name].extend(vargv)); } } };
FakeHero <- { rigidBody = { velocity = null, gravityOn = true }, overrideFallDownHeight = false, fallDownHeight = 900.0, fallDownDamage = 50 };
Npc <- @(pointer) FakeHero;
FakeGhosts <- { created = 0, gone = 0, moved = {}, floor = [] };
createNpc <- function(name) { return -(++FakeGhosts.created); };
spawnNpc <- @(id, instance) FakeGhosts.instance <- instance;
destroyNpc <- @(id) FakeGhosts.gone++;
setPlayerCollision <- @(id, on) null;
enablePlayerInterpolation <- @(id, on) null;
setPlayerAngle <- @(id, angle, smooth) FakeGhosts.angle <- angle;
setPlayerOnFloor <- @(id) FakeGhosts.floor.append(id);
setPlayerPosition <- @(id, x, y, z) FakeGhosts.moved[id] <- { x = x, y = y, z = z };
foreach (i, key in ["W", "S", "D", "E", "Q"]) {
    getroottable()["KEY_" + key] <- 300 + i;
}

WorldTimer <- { frameTimeSecs = 0.016 };
FakeLines <- [];
drawLine3d <- function(x, y, z, x2, y2, z2, r, g, b, depth) { FakeLines.append([x, y, z]); };

// The camera stands 1000 above the ground and looks straight down: a point of the screen is a place, 2000 wide and deep.
Camera.backProject <- @(sx, sy, depth) Vec3((sx / 1920.0 - 0.5) * 200.0, 900.0, (0.5 - sy / 1080.0) * 200.0);
Camera.project <- @(x, y, z) { x = (x / 2000.0 + 0.5) * 1920.0, y = (0.5 - z / 2000.0) * 1080.0 };
Camera.getPosition <- @() Vec3(0.0, 1000.0, 0.0);
Camera.getRotation <- @() Vec3(85.0, 0.0, 0.0);
GameWorld.traceRayFirstHit = function(from, ray, flags) {
    if (ray.y >= 0.0) {
        return { intersect = Vec3(from.x, 5000.0, from.z) };
    }

    local part = -from.y / ray.y;
    return { intersect = Vec3(from.x + ray.x * part, 0.0, from.z + ray.z * part) };
};

function near(a, b) {
    return fabs(a - b) < 2.0;
}

function lastPlace() {
    local call = Calls.top();
    return call[0] == "bteScenePlace" ? split(call[2], ",").map(@(part) part.tofloat()) : null;
}

finish(function() {
    fire("onInit");
    FakeGame.people[heroId] <- { name = "Ja", color = [255, 255, 255], near = true, position = { x = 10.0, y = 100.0, z = 20.0 } };

    // ---- the fall
    npcbCamStart();
    NpcbCam.x = 0.0;
    NpcbCam.y = 1000.0;
    NpcbCam.z = 0.0;
    fire("onRender");
    check("w locie bez predkosci i grawitacji", FakeHero.rigidBody.velocity.y == 0.0 && !FakeHero.rigidBody.gravityOn);
    check("w locie upadek nie boli", fire("onPlayerDamageClient", null, heroId, null));
    check("cios boli", !fire("onPlayerDamageClient", 5, heroId, null));

    // ---- a new object
    npcbPlaceShape(0, "BARREL.3DS", 0, 0, 1, 1, 0);
    npcbPlaceStart("build", "", 0);
    npcbPlaceMove(0.75, 0.5);
    fire("onRender");
    local ghost = NpcbPlace.ghost;
    check("podglad stoi pod kursorem", near(ghost.place.x, 500.0) && near(ghost.place.z, 0.0));
    check("dolem na ziemi", near(ghost.bbox3dWorld.mins.y, 0.0));
    check("przezroczysty i bez kolizji", ghost.visualAlpha < 1.0 && !ghost.cdDynamic && ghost.ignoredByTraceRay);
    check("jest kolo", FakeLines.len() > NPCB_RING_PARTS);
    npcbPlaceTurn(15);
    npcbPlaceTurn(-30);
    fire("onRender");
    check("kolko myszy obraca", near(ghost.turned, 345.0));
    npcbPlaceGrab(0.75, 0.5);
    npcbPlaceDrop();
    local at = lastPlace();
    check("klik stawia", near(at[0], 500.0) && near(at[1], 30.0) && near(at[3], 345.0));

    npcbPlaceGrab(0.75, 0.5);
    npcbPlaceMove(0.95, 0.5);
    fire("onRender");
    check("ciagniecie obraca w strone kursora", near(ghost.turned, 90.0) && near(ghost.place.x, 500.0));
    npcbPlaceLift(20);
    npcbPlaceDrop();
    at = lastPlace();
    check("stawia obrocony i podniesiony", near(at[3], 90.0) && near(at[1], 50.0));
    npcbPlaceStop();
    check("koniec: podglad znika", NpcbPlace.ghost == null && FakeProps.find(ghost) == null);

    // ---- the camera moves, the preview stays under the cursor
    local backProject = Camera.backProject;
    Camera.backProject = @(sx, sy, depth) Vec3(NpcbCam.x + (sx / 1920.0 - 0.5) * 200.0, NpcbCam.y - 100.0, NpcbCam.z + (0.5 - sy / 1080.0) * 200.0);
    NpcbCam.yaw = 0.0;
    NpcbCam.pitch = 60.0;
    npcbPlaceStart("build", "", 0);
    npcbCamInput(NPCB_CAM_FORWARD, 0);
    fire("onRender");
    check("bez kursora nad swiatem nie ma podgladu", !NpcbPlace.isKnown);
    npcbPlaceMove(0.75, 0.5);
    local from = { x = NpcbCam.x, y = NpcbCam.y, z = NpcbCam.z };
    for (local i = 0; i < 50; i++) {
        fire("onRender");
    }

    check("W jedzie w przod po plaskim", near(NpcbCam.z - from.z, 50 * 0.016 * NpcbCam.speed) && near(NpcbCam.y, from.y) && near(NpcbCam.x, from.x));
    npcbCamInput(NPCB_CAM_LEFT, 0);
    from = { x = NpcbCam.x, y = NpcbCam.y, z = NpcbCam.z };
    for (local i = 0; i < 50; i++) {
        fire("onRender");
    }

    check("A jedzie w lewo", near(from.x - NpcbCam.x, 50 * 0.016 * NpcbCam.speed) && near(NpcbCam.z, from.z));
    npcbCamInput(0, 0);
    fire("onRender");
    check("podglad caly czas pod kursorem", near(NpcbPlace.x, NpcbCam.x + 500.0) && near(NpcbPlace.z, NpcbCam.z));
    npcbPlaceStop();
    npcbCamInput(NPCB_CAM_FORWARD, 0);
    from.y = NpcbCam.y;
    fire("onRender");
    check("bez stawiania W leci tam, gdzie patrzy", NpcbCam.y < from.y - 5.0);
    npcbCamInput(0, 0);
    Camera.backProject = backProject;
    NpcbCam.x = 0.0;
    NpcbCam.y = 1000.0;
    NpcbCam.z = 0.0;

    // ---- an object that stands
    Built.things["barrel-1"] <- { kind = 0, model = "BARREL.3DS", name = "", x = 0.0, y = 30.0, z = 0.0, yaw = 0.0, pitch = 0.0, roll = 0.0, scale = 1.0, solid = true };
    Fake.now += 500;
    fire("onRender");
    check("stoi prawdziwy", "barrel-1" in Built.vobs);
    npcbBuiltPick(0.5, 0.5);
    check("klik go wybiera", Calls.top()[0] == "bteBuiltPick" && Calls.top()[1] == "barrel-1");
    npcbBuiltPick(0.9, 0.9);
    check("klik obok nie wybiera", Calls.top()[1] == "");

    npcbPlaceHold("build", "barrel-1", 0, 30, 0, 0);
    Fake.now += 500;
    fire("onRender");
    check("zamiast niego podglad na tym samym miejscu", !("barrel-1" in Built.vobs) && near(NpcbPlace.ghost.place.y, 30.0));
    local edge = NpcbPlace.radius / 2000.0;
    npcbPlaceMove(0.5, 0.5);
    check("srodek to nie kolo", !NpcbPlace.isHot);
    npcbPlaceMove(0.5, 0.5 - edge);
    check("kursor na kole", NpcbPlace.isHot && Calls.top()[0] == "bteRing" && Calls.top()[1]);
    npcbPlaceGrab(0.5, 0.5 - edge);
    npcbPlaceMove(0.5 + edge, 0.5);
    npcbPlaceDrop();
    at = lastPlace();
    check("ciagniecie kola obraca o cwierc", near(at[3], 90.0) && near(at[0], 0.0) && near(at[1], 30.0));
    npcbPlaceStop();
    Fake.now += 500;
    fire("onRender");
    check("prawdziwy wraca", "barrel-1" in Built.vobs);

    // ---- animals
    npcbPlaceShape(3, "WOLF", 0, 0, 1, 3, 300);
    npcbPlaceStart("mob", "", 45);
    npcbPlaceMove(0.25, 0.5);
    fire("onRender");
    check("podglad zwierzecia", FakeGhosts.instance == "WOLF" && near(FakeGhosts.moved[-1].x, -500.0) && near(FakeGhosts.angle, 45.0));
    npcbPlaceGrab(0.25, 0.5);
    npcbPlaceDrop();
    check("zwierze: sto nad ziemia, jak dotad", near(lastPlace()[1], 100.0));

    // ---- back to the ground
    npcbCamStop();
    check("podglad zwierzecia znika", FakeGhosts.gone == FakeGhosts.created);
    check("bohater wraca na ziemie, jeszcze nieruchomy", near(FakeGhosts.moved[heroId].y, 100.0) && FakeStage.frozen);
    for (local i = 0; i < NPCB_LANDING_FRAMES; i++) {
        fire("onRender");
    }

    check("potem moze chodzic", !FakeStage.frozen && FakeStage.alpha == 1.0 && FakeHero.rigidBody.gravityOn && FakeGhosts.floor.find(heroId) != null);
    check("jeszcze chwile bez obrazen", fire("onPlayerDamageClient", null, heroId, null));
    Fake.now += NPCB_LANDING_SAFE + 1;
    check("zwykly upadek znowu boli", !fire("onPlayerDamageClient", null, heroId, null));

    npcbCamStart();
    npcbCamStop();
    npcbCamStart();
    check("szybkie F4 F4 F4: dalej leci", NpcbLanding.place == null && FakeStage.frozen && near(NpcbCam.home.x, 10.0));
    npcbCamStop();
});
