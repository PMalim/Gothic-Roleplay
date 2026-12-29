function list() {
    return Ui.opened("player.list");
}

function rows() {
    return list().tag.list.children;
}

function nameOf(row) {
    return row.children[1].text;
}

finish(function() {
    fire("onInit");
    fakePerson(heroId, "Janek");
    fakeIdentity(heroId, "aaaa");
    fakePerson(1, "Cwaniak77");
    fakeIdentity(1, "bbbb");
    fakePerson(2, "Drugi", false);
    fakeIdentity(2, "cccc");
    fakePerson(3, "WLobby");
    fakePerson(20, "Vino");
    playersGet(2).remember("Bennet", "friend", "");
    fakeFace(heroId, 18);
    fakeFace(2, 9, "Hum_Head_Pony");
    fakeFace(1, 0, "SKE_HEAD");
    FakePings[2] <- 35;

    tap(PlayerListKey);
    check("F5 otwiera", list() != null);
    check("tylko gracze z postacia, bez NPC", rows().len() == 3);
    check("najpierw ja, potem znani, na koncu obcy", nameOf(rows()[0]) == "Janek" && nameOf(rows()[1]) == "Bennet" && nameOf(rows()[2]) == tr("Stranger"));
    check("twarz z tekstury", rows()[0].children[0].file == "NPCB_HEAD_BALD_18.TGA" && rows()[1].children[0].file == "NPCB_HEAD_PONY_9.TGA");
    check("twarz gracza daleko, ktorego gra nie zna", getPlayerVisual(2) == null && rows()[1].children[0].file != null);
    check("bez ludzkiej glowy puste pole", rows()[2].children[0].file == null);
    check("ping", rows()[1].children[3].text == "35 ms" && rows()[0].children[3].text == "");

    local row = rows()[1];
    FakePings[2] <- 80;
    frame(1100);
    check("ping sie zmienia bez budowania od nowa", rows()[1] == row && row.children[3].text == "80 ms");
    fakeFace(2, 40);
    frame(1100);
    check("nowa twarz z serwera", rows()[1].children[0].file == "NPCB_HEAD_BALD_40.TGA");
    fakeLeave(2);
    frame(1100);
    check("kto wyszedl, znika", rows().len() == 2 && list().tag.count.text == "2 / 8");

    tap(PlayerListKey);
    check("F5 zamyka", list() == null);
    Fake.chatOpen = true;
    tap(PlayerListKey);
    check("nie podczas pisania", list() == null);
    Fake.chatOpen = false;
});
