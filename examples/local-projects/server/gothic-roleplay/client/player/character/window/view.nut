// The character window and its tabs.
CharacterTabs <- [
    { id = "stats", title = tr("Statistics"), build = @(body, view) CharacterStatsTab(body, view) },
    { id = "life", title = tr("Life"), build = @(body, view) CharacterLifeTab(body, view) },
    { id = "description", title = tr("Description"), build = @(body, view) CharacterDescriptionTab(body, view) },
    { id = "relations", title = tr("Relations"), build = @(body, view) CharacterRelationsTab(body, view) },
    { id = "recipes", title = tr("Recipes"), build = @(body, view) CharacterRecipesTab(body, view) },
];

class CharacterView {
    tabButtons = null;
    body = null;
    page = null;
    header = null;

    constructor(window) {
        tabButtons = [];
        local card = window.add(UiCard({
            w = 720,
            padding = 22,
            gap = 10,
            scroll = "none",
            responsive = { small = { w = 660, padding = 16, gap = 6 } },
        }));

        header = card.add(UiPanel({ scroll = "none" }));
        buildTabs(card);
        card.add(UiSpacer({ h = 2 }));
        body = card.add(UiPanel({
            h = 480,
            gap = 10,
            scroll = "none",
            responsive = { small = { h = 340 } },
        }));
        card.add(UiOrnament());
        menuBackButton(card.add(UiRow()), window);
        choose(CharacterCard.tab);
    }

    function buildTabs(parent) {
        local view = this;
        local row = parent.add(UiRow({ gap = 0 }));

        foreach (tab in CharacterTabs) {
            tabButtons.append(row.add(UiFlatTab({
                text = tab.title,
                flex = 1,
                tag = tab.id,
                onClick = @(button) view.choose(button.tag),
            })));
        }
    }

    function choose(id) {
        CharacterCard.tab = id;
        foreach (button in tabButtons) {
            button.set({ active = button.tag == id });
        }

        header.clear();
        characterAddHeader(header);
        body.clear();
        foreach (tab in CharacterTabs) {
            if (tab.id == id) {
                page = tab.build(body, this.weakref());
            }
        }
    }

    // A text being written stays as it is.
    function refresh() {
        if (CharacterCard.tab != "description" || CharacterCard.draft == null) {
            choose(CharacterCard.tab);
        }
    }
}
