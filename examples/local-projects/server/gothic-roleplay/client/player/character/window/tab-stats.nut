// Tab: attributes, skills and protection.
CharacterColumnGap <- 40;

class CharacterStatsTab {
    constructor(body, view) {
        local page = body.add(UiPanel({ h = "100%", gap = 18 }));
        characterAddLevel(page);
        addVitals(page);

        local top = addColumns(page);
        characterAddTable(top[0], tr("Attributes"), characterAttributes());
        characterAddTable(top[1], tr("Fight"), characterFight());

        local bottom = addColumns(page);
        characterAddTable(bottom[0], tr("Weapon skills"), characterWeaponSkills());
        characterAddTable(bottom[1], tr("Who you are"), characterOrigin());
        addPerks(page);
    }

    function addColumns(parent) {
        local row = parent.add(UiRow({ gap = CharacterColumnGap }));
        return [
            row.add(UiPanel({ flex = 1, scroll = "none" })),
            row.add(UiPanel({ flex = 1, scroll = "none" })),
        ];
    }

    function addVitals(parent) {
        local row = parent.add(UiRow({ gap = 20 }));
        foreach (vital in characterVitals()) {
            local column = row.add(UiPanel({ flex = 1, gap = 4, scroll = "none" }));
            characterAddRow(column, vital.name, vital.value + " / " + vital.max);
            column.add(UiMeter({ h = 10, color = vital.color, value = vital.value, max = vital.max }));
        }
    }

    function addPerks(parent) {
        if (CharacterCard.perks.len() == 0) {
            return;
        }

        local part = parent.add(UiPanel({ gap = 6, scroll = "none" }));
        characterAddTitle(part, tr("Perks"));
        local columns = addColumns(part);
        foreach (i, perk in CharacterCard.perks) {
            columns[i % 2].add(UiText({ text = perk, color = UiTheme.flatText }));
        }
    }
}
