function wait(milliseconds) {
    for (local passed = 0; passed < milliseconds; passed += 100) {
        frame(100);
    }
}

function reset(animation) {
    FakeWorker.animation = animation;
    FakeWorker.item = null;
    FakeWorker.held = { scemeName = "RAKE" };
    FakeWorker.state = 0;
    FakeWorker.hosted = true;
    FakeWorker.streamed = true;
    FakeWorker.played.clear();
    NpcbWork.idleSince = {};
}

finish(function() {
    fire("onInit");

    reset("S_RUN");
    wait(500);
    check("daje grze chwile", FakeWorker.played.len() == 0);
    wait(1000);
    check("zaczyna grabic", FakeWorker.played.len() == 1 && FakeWorker.played[0] == "S_RAKE_S1");
    check("gra zna narzedzie", FakeWorker.item != null && FakeWorker.state == 1);
    wait(3000);
    check("nie zaczyna w kolko", FakeWorker.played.len() == 1);

    reset("S_RAKE_S0");
    wait(1500);
    check("zatrzymany w pol drogi", FakeWorker.played.len() == 1);

    foreach (animation in ["S_WALKL", "T_RAKE_S1_2_S0", "S_SIT", null]) {
        reset(animation);
        wait(1500);
        check("nie przerywa " + animation, FakeWorker.played.len() == 0);
    }

    reset("S_RUN");
    FakeWorker.hosted = false;
    wait(1500);
    check("tylko host", FakeWorker.played.len() == 0);

    reset("S_RUN");
    FakeWorker.held = { scemeName = "APPLE" };
    wait(1500);
    check("jablkiem sie nie pracuje", FakeWorker.played.len() == 0);

    reset("S_RUN");
    FakeWorker.held = null;
    wait(1500);
    check("puste rece", FakeWorker.played.len() == 0);

    reset("S_RUN");
    FakeGame.weapon = 3;
    wait(1500);
    check("z bronia nie pracuje", FakeWorker.played.len() == 0);
    FakeGame.weapon = 0;
});
