// The chosen recipe: what it needs and how many to make.
CraftNeedRows <- 5;

class CraftDetails {
    view = null;
    recipe = null;
    box = null;
    title = null;
    icon = null;
    rows = null;
    note = null;
    time = null;
    amountInput = null;
    button = null;

    constructor(owner, parent) {
        view = owner.weakref();
        rows = [];

        box = parent.add(UiPanel({
            w = 290,
            gap = 8,
            scroll = "none",
            responsive = { small = { w = 260 } },
        }));

        title = box.add(UiText({ align = "center", wrap = true, color = UiTheme.flatTitle }));
        local frame = box.add(UiRow());
        frame.add(UiSpacer());
        icon = frame.add(UiFlatItem(playerBox(96, 88, 72, { interactive = false })));
        frame.add(UiSpacer());

        buildRows();
        note = box.add(UiText({ wrap = true, align = "center", color = PlayerBonusHarmful }));
        buildActions();
    }

    function buildRows() {
        for (local i = 0; i < CraftNeedRows; i++) {
            local row = box.add(UiRow({ gap = 8 }));
            rows.append({
                row = row,
                icon = row.add(UiFlatItem({ w = 30, h = 30, interactive = false })),
                title = row.add(UiText({ flex = 1, wrap = true, color = UiTheme.flatText })),
                count = row.add(UiText({ w = -1, color = UiTheme.flatValue })),
            });
        }
    }

    function buildActions() {
        local part = this;
        local row = box.add(UiRow({ gap = 8 }));
        time = row.add(UiText({ flex = 1, color = UiTheme.flatDim }));

        amountInput = row.add(UiNumber({
            flat = true,
            w = 66,
            min = 1,
            max = 1,
            value = 1,
            tooltip = tr("How many times"),
            onChange = @(input, value) part.refresh(),
            onSubmit = @(input, text) part.view.craft(),
        }));

        button = row.add(UiFlatButton({
            text = tr("Make"),
            w = 110,
            h = 30,
            onClick = @(button) part.view.craft(),
        }));
    }

    function show(chosen, changed) {
        recipe = chosen;
        box.set({ visible = recipe != null });
        if (recipe == null) {
            return;
        }

        title.set({ text = recipe.title });
        icon.set({ instance = recipe.instance, amount = recipe.amount });
        amountInput.set({ max = uiMax(1, recipe.possible), enabled = canCraft() });
        amountInput.setValue(changed ? 1 : amountInput.value);
        refresh();
    }

    function canCraft() {
        return recipe != null && recipe.possible > 0 && recipe.obstacle == "";
    }

    function refresh() {
        if (recipe == null) {
            return;
        }

        local times = amountInput.value;
        foreach (i, row in rows) {
            local need = i < recipe.needs.len() ? recipe.needs[i] : null;
            row.row.set({ visible = need != null });

            if (need != null) {
                local needed = need.needed * times;
                row.icon.set({ instance = need.instance });
                row.title.set({ text = need.title });
                row.count.set({
                    text = need.has + " / " + needed,
                    color = need.has >= needed ? UiTheme.flatValue : PlayerBonusHarmful,
                });
            }
        }

        local problem = recipe.obstacle;
        if (problem == "" && recipe.possible == 0) {
            problem = tr("Ingredients are missing.");
        }

        note.set({ text = problem, visible = problem != "" });
        time.set({ text = tr("Time: ") + playerBonusTime(recipe.millis * times) });
        button.set({ enabled = canCraft() });
    }
}
