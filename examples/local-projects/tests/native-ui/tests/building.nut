// Objects added with the F4 editor: which of them stand in the world and how.
Vob <- FakeBuiltVob;
MobInter <- FakeBuiltMob;

function builtMessage(isWhole, gone, things) {
    local message = { isWhole = isWhole, gone = gone, ids = [], kinds = [], models = [], names = [], places = [], angles = [], scales = [], solid = [] };
    foreach (thing in things) {
        message.ids.append(thing.id);
        message.kinds.append(thing.kind);
        message.models.append(thing.model);
        message.names.append("");
        message.places.extend([thing.x, 0.0, 0.0]);
        message.angles.extend([90.0, 0.0, 0.0]);
        message.scales.append(2.0);
        message.solid.append(thing.kind != BUILT_EFFECT);
    }

    CSharpProtocol.handlers[BuiltMessage](message);
}

function builtPass() {
    Fake.now += 500;
    fire("onRender");
}

finish(function() {
    fire("onInit");
    FakeGame.people[heroId] <- { name = "Ja", color = [255, 255, 255], near = true, position = { x = 0.0, y = 0.0, z = 0.0 } };
    builtMessage(true, [], [
        { id = "barrel-1", kind = BUILT_THING, model = "BARREL.3DS", x = 500.0 },
        { id = "bed-1", kind = BUILT_MOB, model = "BEDHIGH_PC.ASC", x = 600.0 },
        { id = "lamp-1", kind = BUILT_MOB, model = "FIREPLACE_NW_LAMP_01.ASC", x = 700.0 },
        { id = "smoke-1", kind = BUILT_EFFECT, model = "FIRE_SMOKE.PFX", x = 800.0 },
        { id = "far-1", kind = BUILT_THING, model = "BARREL.3DS", x = 30000.0 },
    ]);
    builtPass();
    check("stoja tylko bliskie", Built.vobs.len() == 4 && !("far-1" in Built.vobs));
    check("obrot i skala", Built.vobs["barrel-1"].turned == 90.0 && Built.vobs["barrel-1"].scaled == 2.0);
    check("beczka zatrzymuje, dym nie", Built.vobs["barrel-1"].cdDynamic && !Built.vobs["smoke-1"].cdDynamic);
    check("lozko jest lozkiem", Built.vobs["bed-1"] instanceof MobBed);
    check("lampa ma swoj ogien", Built.vobs["lamp-1"].fireVobtreeName == "FIRETREE_LAMP.ZEN");
    check("dym nie gasnie", Built.vobs["smoke-1"].visual.neverDies);

    local barrel = Built.vobs["barrel-1"];
    builtPass();
    check("nic nie powstaje od nowa", Built.vobs["barrel-1"] == barrel);

    builtMessage(false, [], [{ id = "barrel-1", kind = BUILT_THING, model = "BARREL.3DS", x = 900.0 }]);
    builtPass();
    check("przestawiona stoi gdzie indziej", Built.vobs["barrel-1"].place.x == 900.0 && FakeProps.find(barrel) == null);

    Built.vobs["bed-1"].npcsCurrent = 1;
    builtMessage(false, ["bed-1"], []);
    builtPass();
    check("lozko, w ktorym ktos lezy, zostaje", "bed-1" in Built.vobs);
    Built.vobs["bed-1"].npcsCurrent = 0;
    builtPass();
    check("puste znika", !("bed-1" in Built.vobs));

    FakeGame.people[heroId].position = { x = 29000.0, y = 0.0, z = 0.0 };
    builtPass();
    check("po przejsciu stoja tamte", "far-1" in Built.vobs && !("barrel-1" in Built.vobs));

    builtMessage(true, [], []);
    builtPass();
    check("nowa lista usuwa wszystko", Built.vobs.len() == 0);
});
