// Relations of the hero with the world.
MenuRelationPages <- [
    { id = "places", title = tr("Places"), empty = tr("No places.") },
    { id = "npcs", title = tr("Characters"), empty = tr("You do not know anybody yet. Talk to someone with the left Ctrl.") },
    { id = "people", title = tr("Players"), empty = tr("You have not named anybody yet. Look at a player and press the left Ctrl.") },
];

class MenuRelationsView {
    window = null;
    guildText = null;
    pageButtons = null;
    list = null;
    page = null;

    constructor(owner) {
        window = owner.weakref();
        pageButtons = [];
        page = MenuRelationPages[0];

        local card = menuCard(owner, tr("Relations"), 560);
        guildText = card.add(UiText({ align = "center", color = UiTheme.flatText }));
        buildPages(card);
        list = card.add(UiPanel({ h = 330, gap = 6 }));
        card.add(UiOrnament());
        menuBackButton(card.add(UiRow()), owner);
        showRows();
    }

    function buildPages(parent) {
        local view = this;
        local row = parent.add(UiRow({ gap = 0 }));

        foreach (item in MenuRelationPages) {
            pageButtons.append(row.add(UiFlatTab({
                text = item.title,
                flex = 1,
                tag = item,
                onClick = @(button) view.choose(button.tag),
            })));
        }
    }

    function choose(chosen) {
        page = chosen;
        list.first = 0;
        showRows();
    }

    function showRows() {
        foreach (button in pageButtons) {
            button.set({ active = button.tag == page });
        }

        guildText.set({
            text = MenuRelations.guild != "" ? tr("You belong to: ") + MenuRelations.guild : "",
        });

        list.clear();
        local rows = page.id == "people" ? menuRelationsPeople() : MenuRelations[page.id];

        if (rows.len() == 0) {
            addHint(MenuRelations.loaded || page.id == "people" ? page.empty : tr("Waiting for the server..."));
            return;
        }

        foreach (row in rows) {
            if (page.id == "people") {
                addPerson(row);
            } else {
                list.add(MenuRelationRow(row));
            }
        }
    }

    function addHint(text) {
        list.add(UiText({ text = text, wrap = true, align = "center", color = UiTheme.flatDim }));
    }

    function addPerson(person) {
        local relation = playerRelation(person.relation);
        local line = list.add(UiRow({ gap = 10 }));

        line.add(UiText({ text = person.name, w = 150, color = UiTheme.flatValue }));
        line.add(UiText({
            text = relation.title,
            w = 100,
            color = UiTheme.flatText,
        }));
        line.add(UiText({ text = person.note, flex = 1, color = UiTheme.flatDim }));
    }
}

Ui.view("menu.relations", function(data) {
    local window = menuWindow();
    window.tag = MenuRelationsView(window);
    menuRelationsAsk();
    return window;
});
