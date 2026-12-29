// What the server says about the character window.
CSharpProtocol.on(CharacterMessage, function(message) {
    characterCardRead(message);
    characterWindowRefresh();
});

CSharpProtocol.on(DescriptionMessage, function(message) {
    if (message.player != heroId) {
        personDescriptionShow(message.player, message.text);
        return;
    }

    characterDescriptionSaved(message.text);
    characterWindowRefresh();
    Ui.toast(tr("Description saved."));
});
