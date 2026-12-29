// What the client puts right on the NPCs it leads: a turn that never ended and an outfit that has gone.
Body <- { armor = null, weapon = null, mode = 0, refuses = false, tries = [], stops = [] };

stopAni = function(id, animation) { Body.stops.append(animation); };

getPlayerArmor = @(id) Body.armor;
getPlayerInstance = @(id) "PC_HERO";
isPlayerCreated = @(id) true;
isPlayerStreamed = @(id) FakeWorker.streamed;
getPlayerMeleeWeapon = @(id) Body.weapon;
getPlayerWeaponMode = @(id) Body.mode;
giveItem = @(id, item, amount) null;
equipItem = function(id, item) {
    Body.tries.append(item.instance);
    if (Body.refuses) {
        return false;
    }

    // Like the game: what is already on comes off.
    local slot = item.instance.find("ITMW") == 0 ? "weapon" : "armor";
    Body[slot] = Body[slot] == null ? item : null;
    return true;
};

function wait(milliseconds) {
    for (local passed = 0; passed < milliseconds; passed += 100) {
        frame(100);
    }
}

function reset(animation) {
    FakeWorker.animation = animation;
    FakeWorker.held = null;
    FakeWorker.hosted = true;
    FakeWorker.streamed = true;
    FakeWorker.played.clear();
    Body.tries.clear();
}

finish(function() {
    fire("onInit");

    reset("S_HGUARD");
    Body.stops.clear();
    wait(1200);
    check("zapomniany krok obrotu gasnie po nazwie", Body.stops.find("T_RUNTURNL") != null && Body.stops.find("T_RUNTURNR") != null);
    check("glowna animacja zostaje", FakeWorker.played.len() == 0 && Body.stops.find("") == null);

    NpcbPosture.turning[FakeWorker.id] <- true;
    Body.stops.clear();
    wait(3500);
    check("trwajacy obrot zostaje", Body.stops.len() == 0);
    delete NpcbPosture.turning[FakeWorker.id];

    reset("S_WALKL");
    FakeWorker.held = { scemeName = "BROOM" };
    wait(1000);
    check("odkladanie ma chwile", FakeWorker.held != null);
    wait(1500);
    check("idacy nie trzyma miotly", FakeWorker.held == null && FakeWorker.kept.scemeName == "BROOM");

    reset("T_BROOM_S1_2_S0");
    FakeWorker.held = { scemeName = "BROOM" };
    check("marsz czeka na odlozenie", !npcbWorkPutAway(FakeWorker.id, 1000) && FakeWorker.held != null);
    check("ale nie bez konca", npcbWorkPutAway(FakeWorker.id, 2300) && FakeWorker.held == null);
    FakeWorker.held = { scemeName = "BROOM" };
    FakeWorker.animation = "S_RUN";
    check("gdy nic nie odklada, idzie od razu", npcbWorkPutAway(FakeWorker.id, 500) && FakeWorker.held == null);

    reset("S_RUN");
    CSharpProtocol.handlers[NpcOutfitMessage]({ npc = FakeWorker.id, armor = "ITAR_BAUBABE_L", weapon = "" });
    wait(1000);
    check("chwile czeka na gre", Body.tries.len() == 0);
    wait(1500);
    check("ubiera rozebrana", Body.tries.len() == 1 && Body.armor.instance == "ITAR_BAUBABE_L");
    wait(5000);
    check("ubranej nie rusza", Body.tries.len() == 1);

    Body.armor = null;
    FakeWorker.hosted = false;
    wait(4000);
    check("cudzych nie ubiera", Body.tries.len() == 1);
    FakeWorker.hosted = true;
    fire("onPlayerDestroy", FakeWorker.id);
    wait(4000);
    check("po zniknieciu zapomina", Body.tries.len() == 1 && NpcbOutfit.worn.len() == 0);

    // ---- the weapon
    reset("S_RUN");
    CSharpProtocol.handlers[NpcOutfitMessage]({ npc = FakeWorker.id, armor = "", weapon = "ITMW_1H_BAU_AXE" });
    Body.mode = 1;
    wait(4000);
    check("w walce broni nie zaklada", Body.tries.len() == 0);
    Body.mode = 0;
    wait(2500);
    check("oddaje zgubiona bron", Body.tries.len() == 1 && Body.weapon.instance == "ITMW_1H_BAU_AXE");
    wait(5000);
    check("uzbrojonego nie rusza", Body.tries.len() == 1);
    Body.weapon = null;
    Body.refuses = true;
    wait(40000);
    check("gdy gra odmawia, w koncu przestaje", NpcbOutfit.worn[FakeWorker.id].weapon.tries == NpcbOutfit.tries);
});
