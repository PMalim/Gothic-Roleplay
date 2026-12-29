// The list of players (F5).
PlayerListKey <- KEY_F5;
PlayerListRefresh <- 1000;
PlayerListRowHeight <- 46;
PlayerListGap <- 6;
PlayerListMostRows <- 7;

class PlayerListView {
    count = null;
    list = null;
    pings = null;
    shown = "";
    checkedAt = 0;

    constructor(window) {
        local card = window.add(UiCard({
            w = 460,
            padding = 14,
            gap = 8,
            scroll = "none",
            responsive = { small = { w = 420, padding = 12, gap = 6 } },
        }));

        local head = card.add(UiRow({ gap = 12 }));
        head.add(UiText({ text = tr("Players on the server"), flex = 1, color = UiTheme.flatTitle }));
        count = head.add(UiText({ text = "", w = 90, align = "right", color = UiTheme.flatDim }));
        list = card.add(UiPanel({ gap = PlayerListGap }));
        menuBackButton(card.add(UiRow()), window);
        refresh();
    }

    function refresh() {
        local people = playerListPeople();
        local state = "";
        checkedAt = getTickCount();
        foreach (person in people) {
            state += person.id + "|" + person.name() + "|" + playerListNote(person) + "|" + playerListFace(person) + "\n";
        }

        if (state != shown) {
            shown = state;
            build(people);
        }

        foreach (id, ping in pings) {
            ping.set({ text = playerListPing(id) });
        }
    }

    function build(people) {
        pings = {};
        list.clear();
        list.h = uiMin(people.len(), PlayerListMostRows) * (PlayerListRowHeight + PlayerListGap);
        count.set({ text = people.len() + " / " + getMaxSlots() });
        foreach (person in people) {
            addPerson(person);
        }
    }

    function addPerson(person) {
        local row = list.add(PlayerListRow({ gap = 12, h = PlayerListRowHeight, padding = 4, scroll = "none" }));
        row.own = person.isHero();
        row.add(PlayerListHead({ file = playerListFace(person), own = row.own, w = PlayerListRowHeight - 8, h = PlayerListRowHeight - 8 }));
        row.add(UiText({ text = person.name(), flex = 1, color = row.own ? UiTheme.flatTitle : UiTheme.flatText }));
        row.add(UiText({ text = playerListNote(person), w = 110, align = "right", color = UiTheme.flatDim }));
        pings[person.id] <- row.add(UiText({ text = playerListPing(person.id), w = 68, align = "right", color = UiTheme.flatDim }));
        row.add(UiPanel({ w = 1 }));
    }
}

Ui.view("player.list", function(data) {
    local window = menuWindow();
    window.tag = PlayerListView(window);
    return window;
});

addEventHandler("onRender", function() {
    local window = Ui.opened("player.list");
    if (window != null && getTickCount() - window.tag.checkedAt >= PlayerListRefresh) {
        window.tag.refresh();
    }
});

addEventHandler("onKeyDown", function(key) {
    if (key != PlayerListKey) {
        return;
    }

    local window = Ui.opened("player.list");
    if (window != null && Ui.activeWindow() == window) {
        window.close();
        return;
    }

    if (!playerFocusBlocked()) {
        Ui.open("player.list");
        Ui.holdKey(key);
    }
});
