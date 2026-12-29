// Page of the gallery: a list and a tree.
function uiGalleryLists(page) {
    local rows = [];

    local names = [
        "Vino", "Maleth", "Hilda", "Lobart", "Cavalorn", "Bartok", "Lares", "Lee", "Wolf", "Gorn",
        "Thekla", "Onar",
    ];

    local states = [tr("work"), tr("sleep"), tr("talk")];

    foreach (i, name in names) {
        rows.append([i + 1, name, states[i % 3], (100 - i * 7) + "%"]);
    }

    local both = page.add(UiRow({ stackBelow = 440, flex = 1 }));

    both.add(UiList({
        columns = [
            { title = tr("No."), w = 34, from = 260 },
            { title = tr("Character") },
            { title = tr("State"), w = 90, from = 200 },
            { title = "HP", w = 55 },
        ],
        items = rows,
        rows = 9,
        flex = 3,
        onActivate = function(list, index) {
            Ui.alert(rows[index][1], tr("Double click or Enter on a row of the list."));
        },
    }));

    both.add(UiTree({
        rows = 9,
        flex = 2,
        nodes = [
            {
                text = tr("Farm"),
                open = true,
                children = [
                    { text = "Vino" },
                    { text = "Hilda", children = [{ text = tr("cooks") }, { text = tr("sleeps") }] },
                ],
            },
            { text = tr("City"), children = [{ text = "Lares" }, { text = "Bartok" }] },
            { text = "Onar", children = [{ text = "Lee" }, { text = "Gorn" }] },
        ],
    }));

    page.add(UiText({
        text = tr("A double click opens details, arrows unfold the tree."),
        wrap = true,
        color = UiTheme.muted,
    }));
}
