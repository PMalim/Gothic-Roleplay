// Details of the chosen item.
PlayerCardLines <- 8;

class PlayerInventoryCard {
    view = null;
    box = null;
    title = null;
    icon = null;
    statRow = null;
    stats = null;
    lineRows = null;
    amountInput = null;
    actionButton = null;
    dropButton = null;

    constructor(owner, parent) {
        view = owner.weakref();
        stats = [];
        lineRows = [];
        build(parent);
    }

    function build(parent) {
        local column = parent.add(UiPanel({
            w = 270,
            h = "100%",
            scroll = "none",
            responsive = { small = { w = 250 } },
        }));

        box = column.add(UiCard({ gap = 8, scroll = "none" }));
        title = box.add(UiText({ wrap = true, align = "center", color = UiTheme.flatTitle }));
        box.add(UiOrnament());

        local frame = box.add(UiRow());
        frame.add(UiSpacer());
        icon = frame.add(UiFlatItem(playerBox(120, 110, 100, { interactive = false })));
        frame.add(UiSpacer());

        buildStats();
        box.add(UiOrnament());
        buildLines();
        buildActions();
    }

    function buildStats() {
        statRow = box.add(UiRow({ gap = 8 }));
        statRow.add(UiSpacer());

        for (local i = 0; i < 2; i++) {
            stats.append({
                image = statRow.add(UiImage({
                    file = UiTheme.texSword,
                    w = 24,
                    h = 24,
                    color = UiTheme.flatIcon,
                })),
                text = statRow.add(UiText({ w = -1, color = UiTheme.flatValue })),
            });

            statRow.add(UiSpacer({ w = i == 0 ? 14 : 0 }));
        }
    }

    function buildLines() {
        for (local i = 0; i < PlayerCardLines; i++) {
            local row = box.add(UiRow({ gap = 8 }));
            lineRows.append({
                row = row,
                text = row.add(UiText({ flex = 1, wrap = true, color = UiTheme.flatText })),
                count = row.add(UiText({ w = -1, color = UiTheme.flatValue })),
            });
        }
    }

    function buildActions() {
        local part = this;
        local row = box.add(UiRow({ gap = 6 }));

        actionButton = row.add(UiFlatButton({
            h = 28,
            flex = 1,
            onClick = @(button) part.view.act(),
        }));

        amountInput = row.add(UiNumber({
            flat = true,
            w = 66,
            min = 1,
            max = 1,
            value = 1,
            tooltip = tr("How many to throw away"),
            onSubmit = @(input, text) part.view.drop(),
        }));

        dropButton = row.add(UiFlatButton({
            text = tr("Throw away"),
            h = 28,
            flex = 1,
            onClick = @(button) part.view.drop(),
        }));
    }

    function show(entry, changed) {
        local item = entry != null ? playerItemFind(entry.key) : null;
        box.set({ visible = item != null });

        if (item == null) {
            return;
        }

        icon.set({ instance = entry.instance });
        title.set({ text = entry.title });
        showStats(playerItemStats(item));
        showLines(playerItemLines(item));

        amountInput.set({
            max = entry.amount,
            visible = !entry.equipped && entry.amount > 1,
        });

        amountInput.setValue(changed ? 1 : amountInput.value);
        dropButton.set({ enabled = !entry.equipped });

        actionButton.set({
            text = PlayerItemActionNames[actionName(entry)],
            enabled = entry.action != "",
        });
    }

    function actionName(entry) {
        if (itemInUse(entry.instance)) {
            return "putAway";
        }

        return entry.action != "" ? entry.action : "use";
    }

    function showStats(values) {
        statRow.set({ visible = values.len() > 0 });

        foreach (i, stat in stats) {
            local used = i < values.len();
            stat.image.set({ visible = used });
            stat.text.set({ visible = used });

            if (used) {
                stat.image.set({ file = values[i].file, tooltip = values[i].name });
                stat.text.set({ text = values[i].value.tostring() });
            }
        }
    }

    function showLines(lines) {
        foreach (i, line in lineRows) {
            local used = i < lines.len();
            line.row.set({ visible = used });

            if (used) {
                line.text.set({ text = lines[i].text });
                line.count.set({ text = lines[i].count });
            }
        }
    }
}
