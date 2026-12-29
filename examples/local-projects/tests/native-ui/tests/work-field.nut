function soil(value, growth, left = 4000) {
    CSharpProtocol.handlers[FieldSoilMessage]({ title = "Pole Lobarta", soil = value, growth = growth, left = left, round = 4000 });
}

function stops() {
    return FakeGame.sent.filter(@(i, message) typeof message == "table" && "stop" in message).len();
}

function work(lasting) {
    CSharpProtocol.handlers[ItemUseStateMessage]({ player = heroId, item = "ITMI_RAKE", hand = 2, lasting = lasting });
}

function moving() {
    FakeGame.items = fakeInventory();
    FakeChat.animation = "S_RAKE_S1";
    tap(KEY_TAB);
    work(false);
    check("jedzenie nie zamyka ekwipunku", Ui.opened("player.inventory") != null);
    work(true);
    soil(50, 100);
    frame(300);
    check("praca zamyka ekwipunek", Ui.opened("player.inventory") == null && Ui.opened("player.work") != null);
    frame(5000);
    check("i trwa bez ruchu", stops() == 0 && itemInUse("ITMI_RAKE"));

    Fake.down[KEY_W] <- true;
    frame(16);
    check("proba ruchu konczy od razu", stops() == 1 && !itemInUse("ITMI_RAKE") && Ui.opened("player.work") == null);
    soil(52, 104);
    frame(16);
    check("spozniona wiadomosc nic nie otwiera", Ui.opened("player.work") == null && stops() == 1);
    delete Fake.down[KEY_W];
    work(false);
    CSharpProtocol.handlers[FieldSoilMessage]({ title = "", soil = 0, growth = 0, left = 0, round = 0 });

    FakeChat.animation = "S_RAKE_S1";
    work(true);
    soil(52, 104);
    frame(16);
    check("nowa praca znowu widoczna", Ui.opened("player.work") != null);
    FakeChat.animation = "S_RUN";
    frame(500);
    check("krotka przerwa w animacji nie szkodzi", stops() == 1);
    frame(1600);
    check("bez animacji nie ma pracy", stops() == 2 && Ui.opened("player.work") == null);
    CSharpProtocol.handlers[FieldSoilMessage]({ title = "", soil = 0, growth = 0, left = 0, round = 0 });
}

finish(function() {
    fire("onInit");
    check("na poczatku nic", Ui.opened("player.work") == null);
    soil(50, 100);
    frame(16);
    local window = Ui.opened("player.work");
    check("widac glebe", window != null && window.tag.title.text == "Pole Lobarta" && window.tag.soil.value == 50.0 && window.tag.soil.text == "50 / 100");
    check("zwykle tempo", window.tag.growth.text == tr("Crops grow at the usual pace"));
    check("nie przejmuje sterowania", !Ui.isOpen() && !Fake.controlsOff);
    frame(2000);
    check("pasek rundy idzie", window.tag.round.value > 45.0 && window.tag.round.value < 55.0);
    soil(82, 164);
    frame(16);
    check("lepsza gleba w tym samym oknie", Ui.opened("player.work") == window && window.tag.state.text == tr("Excellent soil") && window.tag.growth.text.find("+64%") != null);
    check("nowa runda od zera", window.tag.round.value < 5.0);
    soil(10, 60);
    check("jalowa", window.tag.state.text == tr("Barren soil") && window.tag.growth.text.find("-40%") != null);
    frame(16);
    foreach (part in ["title", "state", "growth", "hint"]) {
        local tint = window.tag[part]._views[0].tint;
        check("one text colour: " + part, tint[0] == UiTheme.flatText[0] && tint[1] == UiTheme.flatText[1] && tint[2] == UiTheme.flatText[2]);
    }

    CSharpProtocol.handlers[FieldSoilMessage]({ title = "", soil = 0, growth = 0, left = 0, round = 0 });
    frame(1000);
    check("wynik zostaje na chwile", Ui.opened("player.work") != null && window.tag.soil.value == 10.0);
    frame(3500);
    check("i znika", Ui.opened("player.work") == null);
    moving();
});
