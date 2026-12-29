// From the server's word to the two answers. If the scene fails in any way, the conversation still takes place.
function prologueStart(message) {
    prologueEnd();
    lobbyStageWatch(false);
    Ui.closeAll();
    Lobby.page = "";
    clearMultiplayerMessages();

    Prologue.active = true;
    Prologue.message = message;
    Prologue.checkedAt = 0;
    Ui.open("prologue");
    local screen = prologueScreen();
    screen.onSkip = prologueSkip;
    screen.onChoose = prologueChoose;
    Ui.setFocus(screen);

    Camera.modeChangeEnabled = false;
    Camera.movementEnabled = false;
    setFreeze(true);
    prologueWideShot();
    prologueEnter();
    addEventHandler("onRender", prologueFrame);
}

function prologueEnter() {
    try {
        Prologue.cast = PrologueCast();
        Prologue.cast.enter(Prologue.message.captain);
        Prologue.story = PrologueStory(Prologue.cast);
        prologueScreen().letSkip(true);
    } catch (error) {
        prologueFails(error);
    }
}

// The scene is gone, but the player still gets to choose.
function prologueFails(error) {
    print("Prologue: the scene failed: " + error);
    Prologue.story = null;
    if (Prologue.cast != null) {
        Prologue.cast.leave();
        Prologue.cast = null;
    }

    prologueWideShot();
}

function prologueFrame() {
    local now = getTickCount();
    local screen = prologueScreen();
    if (screen == null) {
        // Something closed the window, e.g. a change of the resolution.
        prologueReopen();
        return;
    }

    if (Ui.focus != screen) {
        Ui.setFocus(screen);
    }

    prologueDaylight(now);
    local story = Prologue.story;
    if (story != null) {
        try {
            story.update(now);
        } catch (error) {
            prologueFails(error);
            story = null;
        }
    }

    prologueCurtain(screen, story);
    screen.update(now);

    if (Prologue.talk == null) {
        if (story == null || story.ended) {
            screen.letSkip(false);
            Prologue.talk = PrologueTalk(Prologue.message);
        }

        return;
    }

    Prologue.talk.update(now);
    if (Prologue.talk.isDone && screen.isBlack()) {
        Prologue.talk.send();
    }
}

function prologueCurtain(screen, story) {
    local isDone = Prologue.talk != null && Prologue.talk.isDone;
    screen.dark(isDone || (story != null && story.time < 0));
}

function prologueReopen() {
    Ui.open("prologue");
    local screen = prologueScreen();
    screen.onSkip = prologueSkip;
    screen.onChoose = prologueChoose;
    screen.darkness = 0.0;
    if (Prologue.talk != null && Prologue.talk.asking != "") {
        Prologue.talk.ask(Prologue.talk.asking);
    }
}

function prologueSkip() {
    if (Prologue.talk != null) {
        Prologue.talk.hurry();
        return;
    }

    local story = Prologue.story;
    if (story == null || story.time < 0) {
        return;
    }

    try {
        story.skip(getTickCount());
    } catch (error) {
        prologueFails(error);
    }
}

function prologueChoose(index) {
    if (Prologue.talk != null) {
        Prologue.talk.answer(index);
    }
}

function prologueSpeaks(isHero) {
    if (Prologue.story != null) {
        Prologue.story.speak(isHero);
    }

    if (isHero) {
        playGesticulation(heroId);
    }
}

function prologueEnd() {
    if (!Prologue.active) {
        return;
    }

    Prologue.active = false;
    removeEventHandler("onRender", prologueFrame);
    Ui.closeView("prologue");
    if (Prologue.cast != null) {
        Prologue.cast.leave();
    }

    Prologue.cast = null;
    Prologue.story = null;
    Prologue.talk = null;
    Prologue.message = null;
    lobbyStageWatch(true);
}

CSharpProtocol.on(PrologueMessage, function(message) {
    prologueStart(message);
});
