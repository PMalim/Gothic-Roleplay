npcbCamSees <- @(x, y) true;

finish(function() {
    fire("onInit");
    FakeGame.people[190] <- { name = "Lobart", color = [255, 255, 255], near = true, position = { x = 0.0, y = 0.0, z = 200.0 } };
    local say = function(text) {
        NpcbView.speech[190] <- { text = text, until = 1000000000 };
        npcbDraw(190, getTickCount(), false, true);
        local overlay = NpcbView.overlays[190];
        overlay.projector.onVisibilityChange(true);
        overlay.projector.onUpdate({ x = 500.0, y = 400.0 }, 300.0);
        return overlay;
    };

    local overlayTop = @() NpcbView.overlays[190].projector.position.y;
    local words = say("Dzien dobry.").speech;
    local label = words.lights[0];
    check("kwestia nad glowa", label.shown && label.text == "Dzien dobry." && words.back.shown);
    check("nie jest zolta", label.tint[0] - label.tint[2] < 30);
    check("srodek nad postacia", abs(label.x + uiTextWidth(label.text, UiTheme.font, words.zoom) / 2 - 500) <= 1 && label.y < 400);
    local back = words.back;
    check("tekst w dymku", back.x < label.x && back.x + back.w > label.x + uiTextWidth(label.text, UiTheme.font, words.zoom) && back.y < label.y && back.y + back.h > label.y);
    check("dzibek konczy sie nad imieniem", words.tail[0].y == back.y + back.h && words.tail[0].y + words.tail.len() == 400 - npcbSpeechRoom(190));
    check("dymek tuz nad glowa", overlayTop() < 130.0);
    local small = label.scale;
    check("mniejsza od imienia", words.zoom < 1.1 * Focus.size * focusNear(190));

    gameSettingSet("names", 150);
    say("Dzien dobry.");
    check("wielkosc z ustawien", fabs(label.scale / small - 1.5) < 0.01);
    gameSettingSet("names", 100);

    say("Plony marne, a podatki coraz wyzsze, i jeszcze wilki znowu podeszly pod zagrode zeszlej nocy.");
    local rows = words.rows.len();
    check("dluga sie lamie: " + rows, rows > 1 && words.lights[rows - 1].shown && words.lights[rows - 1].y > words.lights[0].y);
    say("Tak.");
    check("krotka po dlugiej", words.lights[0].shown && !words.lights[1].shown);

    Fake.screen = { x = 3840, y = 2160, bpp = 32 };
    fire("onChangeResolution");
    say("Tak.");
    check("rosnie z ekranem", label.scale > small * 1.5);

    NpcbView.overlays[190].projector.onVisibilityChange(false);
    check("za kamera znika", !label.shown && !back.shown && !words.tail[0].shown);
    say("Tak.");
    NpcbView.overlays[190].destroy();
    check("po zwolnieniu nic nie zostaje", !label.shown && label.view == null && words.lights.len() == 0);
});
