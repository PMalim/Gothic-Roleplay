// The key of the brotherhood window.
CompanyKey <- KEY_K;

addEventHandler("onKeyDown", function(key) {
    if (key != CompanyKey) {
        return;
    }

    local window = Ui.opened("player.life");
    if (window != null && Ui.activeWindow() == window && window.tag.id == "company" && Ui.focus == null) {
        window.close();
        return;
    }

    if (!playerFocusBlocked()) {
        CSharpProtocol.send(CompanyRequestMessage());
    }
});
