// Tab: relations with communities and people.
class CharacterRelationsTab {
    constructor(body, view) {
        local places = characterStrongest(MenuRelations.places);
        local npcs = characterStrongest(MenuRelations.npcs);
        local list = body.add(UiPanel({ h = "90%", gap = 6 }));

        addGroup(list, tr("Places"), places);
        addGroup(list, tr("Characters"), npcs);

        if (places.len() + npcs.len() == 0) {
            list.add(UiText({
                text = MenuRelations.loaded
                    ? tr("Nobody here has an opinion about you yet.")
                    : tr("Waiting for the server..."),
                wrap = true,
                align = "center",
                color = UiTheme.flatDim,
            }));
        }

        body.add(UiFlatButton({
            text = tr("All relations"),
            h = 30,
            onClick = @(button) Ui.open("menu.relations"),
        }));
    }

    function addGroup(list, title, rows) {
        if (rows.len() == 0) {
            return;
        }

        list.add(UiText({ text = title, color = UiTheme.flatTitle }));
        foreach (row in rows) {
            list.add(MenuRelationRow(row));
        }
    }
}
