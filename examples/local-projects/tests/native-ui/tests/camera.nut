Calls <- [];
NpcbEditor <- { browser = { function call(name, ...) { Calls.append([name].extend(vargv)); } } };

finish(function() {
    fire("onInit");
    local place = function(id, near, x) {
        FakeGame.people[id] <- { name = "Wilk", color = [255, 255, 255], near = near, position = { x = x, y = 0.0, z = 0.0 } };
    };

    // Not streamed: the game says 0,0,0, the server knows better.
    place(300, false, 0.0);
    NpcbCam.on = true;
    npcbCamFollow(300, 9000.0, 1400.0, -23000.0);
    local target = npcbCamTarget();
    check("daleka postac: miejsce z serwera", target.x == 9000.0 && target.y == 1400.0 && target.z == -23000.0);
    check("kamera od razu tam patrzy", NpcbCam.tx == 9000.0 && NpcbCam.tz == -23000.0);
    npcbCamKnown(9100.0, 1400.0, -23000.0);
    check("idzie, gdy serwer ja przesunie", npcbCamTarget().x == 9100.0);
    check("pierscien i klik jej nie dotycza", npcbCamSpot(300) == null);

    FakeGame.people[300].near = true;
    FakeGame.people[300].position = { x = 9200.0, y = 1400.0, z = -23000.0 };
    check("blisko: miejsce z gry", npcbCamTarget().x == 9200.0);
    npcbCamKnown(1.0, 2.0, 3.0);
    check("serwer juz nie przeszkadza", npcbCamTarget().x == 9200.0);

    FakeGame.people[300].near = false;
    FakeGame.people[300].position = { x = 0.0, y = 0.0, z = 0.0 };
    check("zniknela: ostatnie znane miejsce", npcbCamTarget().x == 9200.0);
    npcbCamFollow(-1, 50.0, 60.0, 70.0);
    check("samo miejsce bez postaci", npcbCamTarget().x == 50.0);
    npcbCamFree();
    npcbCamKnown(1.0, 2.0, 3.0);
    check("wolna kamera zostaje wolna", NpcbCam.known == null);
    check("numer, ktorego gra nie zna", npcbCamSpot(999) == null && npcbCamSpot(-1) == null);
    NpcbCam.on = false;
});
