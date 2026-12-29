// Signing in, a new account and recovering the password.
LobbyForms <- {
    login = {
        title = tr("Login"),
        send = tr("Log in"),
        links = [["register", tr("Create account")], ["recover", tr("Forgot password")]],
    },
    register = {
        title = tr("New account"),
        send = tr("Create account"),
        links = [["login", tr("I have an account")]],
    },
    recover = {
        title = tr("New password"),
        send = tr("Set password"),
        links = [["login", tr("Back to login")]],
    },
};

class LobbyLoginView {
    kind = "";
    window = null;
    login = null;
    code = null;
    password = null;
    repeated = null;
    remember = null;
    send = null;
    problem = null;
    waits = false;

    constructor(name) {
        kind = name;
        local form = LobbyForms[name];
        local made = lobbyCentre("Gothic Roleplay");
        local card = made.card;
        window = made.window;
        made.window.tag = this;

        card.add(UiText({ text = form.title, align = "center", color = UiTheme.flatValue }));
        buildFields(card);

        local view = this;
        problem = card.add(LobbyProblem());
        send = lobbyButton(card, form.send, @() view.submit(), { solid = true, active = true });
        card.add(UiOrnament());

        foreach (link in form.links) {
            local target = link[0];
            lobbyButton(card, link[1], @() lobbyShow("lobby.login", target), { h = 30 });
        }

        lobbyButton(card, tr("Quit game"), @() menuAskExit(), { h = 30 });
    }

    function buildFields(card) {
        login = lobbyInput(card, tr("User name"), { maxLength = 20, text = lobbyRememberedLogin() });
        if (kind == "recover") {
            code = lobbyInput(card, tr("Recovery code"), { maxLength = 24, placeholder = "XXXX-XXXX-XXXX-XXXX" });
        }

        password = lobbyInput(card, kind == "recover" ? tr("New password") : tr("Password"), { maxLength = 64, password = true });
        if (kind != "login") {
            repeated = lobbyInput(card, tr("Repeat password"), { maxLength = 64, password = true });
        }

        remember = card.add(UiCheckbox({ text = tr("Remember me"), checked = lobbyRemembers() }));

        local view = this;
        foreach (input in [login, code, password, repeated]) {
            if (input != null) {
                input.onSubmit = @(control, text) view.submit();
            }
        }
    }

    function skipsPassword() {
        return kind == "login" && password.text == "" && remember.checked && lobbyCanSkipPassword(login.text);
    }

    // A remembered player signs in without touching anything.
    function signInAgain() {
        if (skipsPassword()) {
            submit();
        }
    }

    function opened() {
        lobbyStageShow(null, "view");
        Ui.setFocus(login.text == "" ? login : (code != null ? code : password));
    }

    function mistake() {
        if (login.text.len() < 3) {
            return tr("The user name needs at least 3 characters.");
        }

        if (code != null && code.text == "") {
            return tr("Enter the code you were shown when you created the account.");
        }

        if (kind == "login") {
            return password.text == "" && !skipsPassword() ? tr("Enter the password.") : "";
        }

        if (password.text.len() < LobbyShortestPassword) {
            return tr("The password needs at least 8 characters.");
        }

        return password.text != repeated.text ? tr("The passwords do not match.") : "";
    }

    function submit() {
        if (waits) {
            return;
        }

        local wrong = mistake();
        problem.say(wrong);
        if (wrong != "") {
            return;
        }

        wait(true);
        if (skipsPassword()) {
            lobbySendToken();
        } else {
            lobbySendAccount(LobbyRequest[kind], login.text, password.text, code != null ? code.text : "", remember.checked);
        }
    }

    function wait(on) {
        waits = on;
        send.set({ enabled = !on, text = on ? tr("Waiting for the server...") : LobbyForms[kind].send });
    }

    function reply(text) {
        wait(false);
        problem.say(text);
    }
}

Ui.view("lobby.login", function(data) {
    return lobbyHandOver(LobbyLoginView(data != null ? data : "login"));
});
