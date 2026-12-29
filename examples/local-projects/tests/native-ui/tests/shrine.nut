function shrine() {
    return Ui.opened("player.shrine");
}

function actions() {
    return FakeGame.sent.filter(@(i, message) typeof message == "table" && "faithAction" in message).map(@(message) message.faithAction);
}

function visits() {
    return FakeGame.sent.filter(@(i, message) typeof message == "table" && "shrine" in message).len();
}

finish(function() {
    fire("onInit");
    local statue = MobInter("INNOS");
    check("kleka gra, nie my", !fire("onMobInterStartInteraction", heroId, statue));
    fire("onMobInterStateChange", heroId, statue, -1, 0);
    check("dopiero kleczenie otwiera", visits() == 0);
    fire("onMobInterStateChange", 5, statue, 0, 1);
    check("cudza modlitwa nic nie robi", visits() == 0);
    fire("onMobInterStateChange", heroId, statue, 0, 1);
    check("prosba o okno", visits() == 1);

    fakeShrine("Innos", "");
    frame();
    local view = shrine().tag;
    check("okno w kolorach boga", view.look == ShrineLooks.Innos && view.sign.look.sign == "NPCB_GOD_INNOS.TGA");
    click(buttonOf(shrine(), "follow"));
    check("pierwsza wiara bez pytania", actions().len() == 1 && actions()[0] == "follow");

    fakeShrine("Innos", "Innos");
    check("wiara i progi", view.bar.value == 42 && view.bar.marks.len() == 4);
    frame();
    click(buttonOf(shrine(), "pray"));
    check("modlitwa", actions()[1] == "pray");
    fakeShrine("Innos", "Innos", 10000);
    frame(5000);
    check("pasek modlitwy rosnie", view.prayer != null && view.prayer.value >= 4900 && view.prayer.value < 10000);
    fakeShrine("Innos", "Innos");
    check("po modlitwie bez paska", view.prayer == null);

    frame();
    click(buttonOf(shrine(), "abandon"));
    check("odejscie pyta", view.asked && actions().len() == 2);
    frame();
    click(buttonOf(shrine(), "abandon"));
    check("drugi raz odchodzi", actions()[2] == "abandon");

    fakeShrine("Beliar", "Innos");
    frame();
    check("inny bog, inne okno", view.look == ShrineLooks.Beliar && view.bar.value == 0);
    frame();
    click(buttonOf(shrine(), "follow"));
    check("zmiana boga pyta", view.asked && actions().len() == 3);

    fire("onMobInterStateChange", heroId, statue, 1, 0);
    check("wstanie zamyka", shrine() == null && actions().top() == "close");
    fakeShrine("Adanos", "");
    tap(KEY_ESCAPE);
    frame();
    check("esc zamyka i mowi serwerowi", shrine() == null && actions().len() == 5);
    CSharpProtocol.handlers[FaithMessage]({ name = "" });
    check("zamkniecie z serwera bez okna", shrine() == null);
});
