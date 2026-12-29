// The character creator: steps, the preview and the buttons.
LobbySteps <- [LobbyNameStep(), LobbyShapeStep(), LobbySkinStep(), LobbyFaceStep()];

class LobbyCreatorView {
    window = null;
    draft = null;
    step = 0;
    reached = 0;
    page = null;
    tabs = null;
    panel = null;
    problem = null;
    back = null;
    forward = null;
    waits = false;

    constructor(character) {
        draft = LobbyDraft(character);
        tabs = [];
        local made = lobbySide(tr("New character"));
        local card = made.card;
        window = made.window;
        made.window.tag = this;

        local view = this;
        local row = card.add(UiRow({ gap = 5 }));
        foreach (i, item in LobbySteps) {
            tabs.append(row.add(UiFlatButton({
                text = item.title,
                h = 30,
                flex = 1,
                tag = i,
                onClick = @(button) view.go(button.tag),
            })));
        }

        panel = card.add(UiPanel({ flex = 1, gap = 10 }));
        problem = card.add(LobbyProblem());
        lobbyButton(card, tr("Random look"), @() view.shuffle(), { h = 30 });
        card.add(UiOrnament());

        local actions = card.add(UiRow({ gap = 8 }));
        back = lobbyButton(actions, tr("Back"), @() view.previous(), { flex = 1, h = 40 });
        forward = lobbyButton(actions, tr("Next"), @() view.next(), { flex = 1, h = 40, solid = true, active = true });
    }

    function opened() {
        refresh();
    }

    function show() {
        lobbyStageShow(draft.look, LobbySteps[step].shot);
    }

    function refresh() {
        panel.clear();
        LobbySteps[step].build(panel, this);

        foreach (tab in tabs) {
            tab.set({ active = tab.tag == step, enabled = tab.tag <= reached });
        }

        back.set({ text = step > 0 ? tr("Back") : (Lobby.characters.len() > 0 ? tr("Cancel") : tr("Log out")) });
        forward.set({
            enabled = !waits,
            text = waits ? "Czekam..." : (step < LobbySteps.len() - 1 ? tr("Next") : tr("Create character")),
        });
        show();
    }

    function go(index) {
        if (index > reached || waits) {
            return;
        }

        step = index;
        page = null;
        problem.say("");
        refresh();
    }

    function shuffle() {
        draft.shuffle();
        page = null;
        refresh();
    }

    function facePage(faces, pages) {
        if (page == null || page >= pages) {
            local index = faces.find(draft.look.face);
            page = index != null ? index / LobbyFacesOnPage : 0;
        }

        return page;
    }

    function previous() {
        if (step > 0) {
            go(step - 1);
        } else if (Lobby.characters.len() > 0) {
            lobbyShow("lobby.characters");
        } else {
            lobbyLogOut();
        }
    }

    function next() {
        if (waits) {
            return;
        }

        local isLast = step == LobbySteps.len() - 1;
        if (step > 0 && !isLast || step == 0 && draft.key != "") {
            advance();
            return;
        }

        waits = true;
        problem.say("");
        refresh();
        lobbySendLook(!isLast, draft.key, draft.name, draft.look);
    }

    function advance() {
        reached = uiMax(reached, step + 1);
        go(step + 1);
    }

    function reply(text) {
        local checked = waits && step == 0;
        waits = false;

        if (text == "" && checked) {
            advance();
            return;
        }

        refresh();
        problem.say(text);
    }
}

Ui.view("lobby.creator", function(data) {
    return lobbyHandOver(LobbyCreatorView(data));
});
