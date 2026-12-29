// Choosing a character.
class LobbyCharactersView {
    window = null;
    rows = null;
    play = null;
    problem = null;

    constructor() {
        rows = [];
        local made = lobbySide(tr("Your characters"));
        local card = made.card;
        window = made.window;
        made.window.tag = this;

        card.add(UiText({ text = tr("Account: ") + Lobby.login, align = "center", color = UiTheme.flatDim }));
        local view = this;
        local list = card.add(UiPanel({ flex = 1, gap = 8 }));

        foreach (i, character in Lobby.characters) {
            rows.append(list.add(LobbyCharacterRow({
                name = character.name,
                about = character.look != null ? character.time : tr("Choose a look to play"),
                tag = i,
                onClick = @(row) view.choose(row.tag),
            })));
        }

        if (Lobby.characters.len() < Lobby.limit) {
            lobbyButton(list, tr("New character"), @() lobbyShow("lobby.creator"));
        }

        problem = card.add(LobbyProblem());
        play = lobbyButton(card, tr("Play"), @() view.enter(), { solid = true, active = true, h = 44 });
        card.add(UiOrnament());

        local actions = card.add(UiRow({ gap = 8 }));
        lobbyButton(actions, tr("Log out"), @() lobbyLogOut(), { h = 30, flex = 1 });
        lobbyButton(actions, tr("Quit game"), @() menuAskExit(), { h = 30, flex = 1 });
    }

    function opened() {
        choose(uiMin(Lobby.chosen, Lobby.characters.len() - 1));
    }

    function choose(index) {
        Lobby.chosen = index;
        foreach (row in rows) {
            row.set({ active = row.tag == index });
        }

        local character = lobbyCharacter();
        play.set({ enabled = true, text = character.look != null ? tr("Play") : tr("Choose look") });
        problem.say("");
        lobbyStageShow(character.look, "body");
    }

    function enter() {
        local character = lobbyCharacter();
        if (character.look == null) {
            lobbyShow("lobby.creator", character);
            return;
        }

        play.set({ enabled = false, text = tr("Entering the world...") });
        lobbyPlaceLeave(true);
        CSharpProtocol.send(CharacterChooseMessage(character.key));
    }

    function reply(text) {
        lobbyPlaceLeave(false);
        play.set({ enabled = true, text = tr("Play") });
        problem.say(text);
    }
}

Ui.view("lobby.characters", function(data) {
    return lobbyHandOver(LobbyCharactersView());
});
