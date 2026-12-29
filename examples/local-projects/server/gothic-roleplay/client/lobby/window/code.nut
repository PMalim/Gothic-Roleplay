// The recovery code, shown once after making an account.
class LobbyCodeView {
    window = null;
    code = "";

    constructor(text) {
        code = text;
        local made = lobbyCentre(tr("Recovery code"));
        local card = made.card;
        window = made.window;
        made.window.tag = this;

        card.add(UiText({
            text = tr("Keep this code in a safe place. It is the only way to set a new password if you forget yours. You will not see it again."),
            wrap = true,
            align = "center",
            color = UiTheme.flatText,
        }));
        card.add(UiText({ text = code, align = "center", color = UiTheme.flatLit, zoom = 1.3 }));
        lobbyButton(card, tr("Copy code"), function() {
            setClipboardText(text);
            Ui.toast(tr("Code copied."));
        });
        lobbyButton(card, tr("Saved it, next"), @() lobbyCodeDone(), { solid = true, active = true });
    }

    function opened() {
        lobbyStageShow(null, "view");
    }

    function reply(text) {
        Lobby.login = "";
        Ui.toast(text);
    }
}

function lobbyCodeDone() {
    if (Lobby.login == "") {
        lobbyShow("lobby.login");
    } else {
        lobbyOpenCharacters();
    }
}

Ui.view("lobby.code", function(data) {
    return lobbyHandOver(LobbyCodeView(data));
});
