production <- { value = 0, function getValue() { return value; }, function setValue(next) { value = next; } };

function beds() {
    return FakeGame.sent.filter(@(i, message) typeof message == "table" && "bed" in message).map(@(message) message.bed);
}

finish(function() {
    fire("onInit");
    local symbol = Daedalus.symbol;
    Daedalus.symbol <- @(name) name == "PLAYER_MOBSI_PRODUCTION" ? production : symbol(name);
    local bed = MobInter("BEDHIGH");

    check("lozko zostaje w grze", !fire("onMobInterStartInteraction", heroId, bed) && beds().len() == 0);
    production.value = 2;
    frame();
    check("gra nie pyta o sen", production.value == 0);
    fire("onMobInterStateChange", 5, bed, 0, 1);
    fire("onMobInterStateChange", heroId, MobInter("BENCH"), 0, 1);
    check("cudze lozko i lawka nic nie daja", beds().len() == 0);

    fire("onMobInterStateChange", heroId, bed, 0, 1);
    fire("onMobInterStateChange", heroId, bed, 0, 1);
    check("lezy", beds().len() == 1 && beds()[0]);
    CSharpProtocol.handlers[CraftProgressMessage]({ title = "Odpoczywasz", number = 1, amount = 1, millis = 100 });
    frame();
    check("pasek odpoczynku", Ui.opened("player.crafting.progress") != null);

    fire("onMobInterStateChange", heroId, bed, 1, 0);
    fire("onMobInterStopInteraction", heroId, bed);
    check("wstaje raz", beds().len() == 2 && !beds()[1]);
    production.value = 2;
    frame();
    check("inne prace gry zostaja", production.value == 2);
    CSharpProtocol.handlers[CraftProgressMessage]({ title = "", number = 0, amount = 0, millis = 0 });
});
