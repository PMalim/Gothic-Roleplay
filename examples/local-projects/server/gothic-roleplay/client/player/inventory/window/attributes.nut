// Attributes of the hero next to the items.
class PlayerInventoryAttributes {
    strength = null;
    dexterity = null;
    gold = null;

    constructor(parent) {
        local row = parent.add(UiRow({ gap = 6 }));
        strength = add(row, UiTheme.texArm, tr("Strength"));
        row.add(UiSpacer({ w = 10 }));
        dexterity = add(row, UiTheme.texTarget, tr("Dexterity"));
        row.add(UiSpacer());
        gold = add(row, UiTheme.texCoins, tr("Gold"));
    }

    function add(row, file, tooltip) {
        row.add(UiImage({
            file = file,
            w = 20,
            h = 20,
            color = UiTheme.flatIcon,
            tooltip = tooltip,
        }));

        return row.add(UiText({ w = -1, color = UiTheme.flatText }));
    }

    function show(hero, entries) {
        strength.set({ text = hero.strength().tostring() });
        dexterity.set({ text = hero.dexterity().tostring() });
        gold.set({ text = goldIn(entries).tostring() });
    }

    function goldIn(entries) {
        local sum = 0;
        foreach (entry in entries) {
            if (entry.instance.toupper() == PlayerGoldInstance) {
                sum += entry.amount;
            }
        }

        return sum;
    }
}
