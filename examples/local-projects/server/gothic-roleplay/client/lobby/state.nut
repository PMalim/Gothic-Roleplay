// Which window of the lobby is open and what the account has.
Lobby <- {
    active = false,
    page = "",
    data = null,
    login = "",
    limit = 0,
    characters = [],
    chosen = 0,
    hadChat = true,
};

function lobbyIsOpen() {
    return Lobby.active;
}

function lobbyView() {
    local window = Lobby.page != "" ? Ui.opened(Lobby.page) : null;
    return window != null ? window.tag : null;
}

function lobbyShow(page, data = null) {
    local before = Lobby.page;
    Lobby.page = page;
    Lobby.data = data;

    if (before != "") {
        Ui.closeView(before);
    }

    local window = Ui.open(page, data);
    window.tag.opened();
}

function lobbyStart() {
    clearMultiplayerMessages();

    if (!Lobby.active) {
        Lobby.active = true;
        Lobby.hadChat = chatIsShown();
        chatShow(false);
        Ui.closeAll();
        territoryForget();
        characterCardForget();
        lobbyStageStart();
    }

    Lobby.characters = [];
    Lobby.chosen = 0;
    lobbyShow("lobby.login");
}

function lobbyEnd(hour, minute) {
    if (!Lobby.active) {
        return;
    }

    Lobby.active = false;
    Ui.closeView(Lobby.page);
    Lobby.page = "";
    Lobby.data = null;
    Lobby.characters = [];
    lobbyStageEnd(hour, minute);
    chatShow(Lobby.hadChat);
}

function lobbyCharacter() {
    return Lobby.chosen < Lobby.characters.len() ? Lobby.characters[Lobby.chosen] : null;
}

function lobbyChooseNamed(name) {
    foreach (i, character in Lobby.characters) {
        if (character.name == name) {
            Lobby.chosen = i;
        }
    }
}

function lobbyOpenCharacters() {
    if (Lobby.characters.len() == 0) {
        lobbyShow("lobby.creator");
    } else {
        lobbyShow("lobby.characters");
    }
}
