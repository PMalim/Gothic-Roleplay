// What the server says before the player enters the world.
addEventHandler("onInit", function() {
    clearMultiplayerMessages();
});

function lobbyReply(text) {
    local view = lobbyView();
    if (view != null) {
        view.reply(text);
    }
}

CSharpProtocol.on(LobbyMessage, function(message) {
    prologueEnd();
    lobbyLooksRead(message);
    Lobby.login = "";
    lobbyStart();
    lobbyView().signInAgain();
});

CSharpProtocol.on(AccountTokenMessage, function(message) {
    lobbyKeepToken(message.token);
});

CSharpProtocol.on(AccountReplyMessage, function(message) {
    if (message.code != "") {
        lobbyShow("lobby.code", message.code);
    } else {
        lobbyReply(message.error);
    }
});

CSharpProtocol.on(CharactersMessage, function(message) {
    Lobby.login = message.login;
    Lobby.limit = message.limit;
    Lobby.characters = [];
    Lobby.chosen = 0;

    foreach (i, key in message.keys) {
        Lobby.characters.append({
            key = key,
            name = message.names[i],
            time = message.times[i],
            look = message.heads[i] == "" ? null : {
                female = message.females[i],
                skin = message.skins[i],
                head = message.heads[i],
                face = message.faces[i],
                height = message.heights[i],
                build = message.builds[i],
            },
        });
    }

    if (Lobby.page == "lobby.creator" && lobbyView() != null) {
        lobbyChooseNamed(lobbyView().draft.name);
    }

    if (Lobby.page != "lobby.code") {
        lobbyOpenCharacters();
    }
});

CSharpProtocol.on(CharacterReplyMessage, function(message) {
    lobbyReply(message.error);
});

CSharpProtocol.on(WorldEnteredMessage, function(message) {
    prologueEnd();
    lobbyEnd(message.hour, message.minute);
});
