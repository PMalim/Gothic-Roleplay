// The crafting window.
class CraftView {
    heading = null;
    hint = null;
    list = null;
    details = null;
    chosen = "";

    constructor(window) {
        local card = window.add(UiCard({
            w = 660,
            padding = 22,
            gap = 10,
            scroll = "none",
            responsive = { small = { w = 600, padding = 16, gap = 6 } },
        }));

        heading = card.add(UiText({ align = "center", color = UiTheme.flatTitle }));
        card.add(UiOrnament());

        local columns = card.add(UiRow({ gap = 24 }));
        list = CraftList(this, columns);
        details = CraftDetails(this, columns);
        hint = card.add(UiText({ align = "center", wrap = true, color = UiTheme.flatDim }));
        card.add(UiOrnament());
        menuBackButton(card.add(UiRow()), window);
    }

    function show(message) {
        heading.set({ text = message.station });
        list.show(craftRecipes(message));

        if (list.recipes.len() == 0) {
            hint.set({ text = tr("You do not know any recipe for this station yet. Find one and use it from your inventory.") });
        } else {
            hint.set({ text = message.unknown > 0 ? tr("Unknown recipes: ") + message.unknown : "" });
        }

        local keeps = list.find(chosen) != null;
        if (!keeps) {
            chosen = list.recipes.len() > 0 ? list.recipes[0].id : "";
        }

        showChosen(!keeps);
    }

    function select(id) {
        local changed = id != chosen;
        chosen = id;
        showChosen(changed);
    }

    function showChosen(changed) {
        list.mark(chosen);
        details.show(list.find(chosen), changed);
    }

    function craft() {
        if (details.canCraft()) {
            CSharpProtocol.send(CraftRequestMessage(chosen, details.amountInput.value, craftIsWorking()));
        }
    }
}
