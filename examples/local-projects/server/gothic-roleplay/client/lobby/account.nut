// Signing in: requests, the proof of the password and the kept login.
LobbyRequest <- { login = 0, register = 1, recover = 2, token = 3 };
LobbyShortestPassword <- 8;

function lobbyProof(login, password) {
    return sha256("gothic-roleplay\n" + login.tolower() + "\n" + password);
}

function lobbyRememberedLogin() {
    local login = uiStored("lobby.login");
    return typeof login == "string" ? login : "";
}

function lobbyRemembers() {
    return uiStored("lobby.remember") == true;
}

// The server gives a random token to keep, so the password is never written to the disk.
function lobbyToken() {
    local token = uiStored("lobby.token");
    return typeof token == "string" ? token : "";
}

function lobbyKeepToken(token) {
    uiStore("lobby.token", token);
}

function lobbyCanSkipPassword(login) {
    return lobbyToken() != "" && login.tolower() == lobbyRememberedLogin().tolower();
}

function lobbySendAccount(kind, login, password, code, remember) {
    uiStore("lobby.login", login);
    uiStore("lobby.remember", remember);
    lobbyKeepToken("");
    CSharpProtocol.send(AccountMessage(kind, login, lobbyProof(login, password), code, remember));
}

function lobbySendToken() {
    CSharpProtocol.send(AccountMessage(LobbyRequest.token, lobbyRememberedLogin(), lobbyToken(), "", true));
}

function lobbyLogOut() {
    local token = lobbyToken();
    lobbyKeepToken("");
    CSharpProtocol.send(LogoutMessage(token));
}

function lobbySendLook(onlyCheck, key, name, look) {
    CSharpProtocol.send(CharacterCreateMessage(
        onlyCheck,
        key,
        name,
        look.female,
        look.skin,
        look.head,
        look.face,
        look.height,
        look.build
    ));
}
