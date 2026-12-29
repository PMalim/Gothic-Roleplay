// What the server says about a conversation and a trade.
CSharpProtocol.on(DialogueMessage, function(message) {
    local isNew = Ui.opened("dialogue.talk") == null;
    if (isNew) {
        Ui.closeAll();
        Ui.open("dialogue.talk");
        dialogueFaceNpc(message.npc);
    }

    local stage = dialogueStage();
    stage.hear(message);
    Ui.setFocus(stage);
});

CSharpProtocol.on(TradeMessage, function(message) {
    local stage = dialogueStage();
    if (stage == null) {
        return;
    }

    stage.choices.set({ visible = false });
    Ui.open("dialogue.trade").tag.show(message);
});

CSharpProtocol.on(DialogueEndMessage, function(message) {
    local window = Ui.opened("dialogue.talk");
    if (window != null) {
        Ui.closeView("dialogue.trade");
        window.onClose = null;
        window.close();
    }
});
