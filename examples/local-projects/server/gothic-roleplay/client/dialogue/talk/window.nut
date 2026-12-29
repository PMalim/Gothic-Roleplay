// Opens the conversation and turns the hero towards the NPC.
Ui.view("dialogue.talk", function(data) {
    local window = UiWindow({
        frameless = true,
        movable = false,
        padding = 0,
        w = "100%",
        h = "100%",
        scroll = "none",
    });

    window.tag = window.add(DialogueStage({ flex = 1 }));
    window.onClose = function(window) {
        Ui.closeView("dialogue.trade");
        CSharpProtocol.send(DialogueChoiceMessage(DialogueEndOption));
    };

    return window;
});

function dialogueStage() {
    local window = Ui.opened("dialogue.talk");
    return window != null ? window.tag : null;
}

function dialogueFaceNpc(id) {
    local hero = getPlayerPosition(heroId);
    local target = getPlayerPosition(id);

    if (hero != null && target != null) {
        setPlayerAngle(heroId, getVectorAngle(hero.x, hero.z, target.x, target.z));
    }
}

addEventHandler("onRender", function() {
    local stage = dialogueStage();
    if (stage != null) {
        stage.update(getTickCount());
    }
});
