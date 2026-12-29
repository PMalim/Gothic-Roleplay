// The things of the hero, the number of pieces and the gold to add to the offer.
ExchangeOwnColumns <- 10;
ExchangeOwnRows <- 2;

class ExchangeBelongings {
    view = null;
    grid = null;
    things = null;
    signature = null;
    chosen = "";
    clickedInstance = "";
    clickedAt = 0;
    title = null;
    amountInput = null;
    giveButton = null;
    goldInput = null;
    goldButton = null;

    constructor(owner, parent) {
        view = owner.weakref();
        things = [];

        parent.add(UiText({ text = tr("Your things"), align = "center", color = UiTheme.flatValue }));
        grid = parent.add(UiGrid({
            columns = ExchangeOwnColumns,
            gap = 6,
            h = heightFor(68),
            responsive = {
                medium = { h = heightFor(60) },
                small = { h = heightFor(54) },
            },
        }));
        addActions(parent);
        fill();
        showChosen(true);
    }

    function heightFor(tile) {
        return ExchangeOwnRows * tile + (ExchangeOwnRows - 1) * 6 + 6;
    }

    function addActions(parent) {
        local part = this;
        local row = parent.add(UiRow({ gap = 8, scroll = "none" }));
        title = row.add(UiText({ flex = 1, color = UiTheme.flatText }));
        amountInput = row.add(UiNumber({
            flat = true,
            w = 76,
            h = 30,
            min = 1,
            max = 1,
            value = 1,
            tooltip = tr("How many"),
            onSubmit = @(input, text) part.give(),
        }));
        giveButton = row.add(UiFlatButton({ text = tr("Add"), w = 90, h = 30, onClick = @(button) part.give() }));

        row.add(UiPanel({ w = 16 }));
        row.add(UiFlatItem({ w = 28, h = 28, plain = true, interactive = false, instance = PlayerGoldInstance }));
        goldInput = row.add(UiNumber({
            flat = true,
            w = 96,
            h = 30,
            min = 0,
            max = 0,
            value = 0,
            tooltip = tr("How much gold you give"),
            onSubmit = @(input, text) part.giveGold(),
        }));
        goldButton = row.add(UiFlatButton({ text = tr("Give gold"), w = 110, h = 30, onClick = @(button) part.giveGold() }));
    }

    function show(list, offeredGold) {
        local wealth = exchangeGoldOf(list) + offeredGold;
        goldInput.set({ max = wealth, enabled = wealth > 0, tooltip = tr("You have gold: ") + wealth });
        goldButton.set({ enabled = wealth > 0 });
        if (Ui.focus != goldInput) {
            goldInput.setValue(uiMin(goldInput.value, wealth));
        }

        local goods = exchangeWithoutGold(list);
        local current = exchangeSignature(goods);
        if (current == signature) {
            return;
        }

        signature = current;
        things = goods;
        fill();
        showChosen(false);
    }

    function fill() {
        local part = this;
        local rows = (things.len() + ExchangeOwnColumns - 1) / ExchangeOwnColumns;
        local places = uiMax(ExchangeOwnRows, rows) * ExchangeOwnColumns;
        while (grid.children.len() > places) {
            grid.children.top().destroy();
        }

        while (grid.children.len() < places) {
            grid.add(UiFlatItem(playerBox(68, 60, 54, {
                onClick = @(tile) part.clicked(tile),
            })));
        }

        foreach (i, tile in grid.children) {
            local thing = i < things.len() ? things[i] : null;
            tile.set({
                instance = thing != null ? thing.instance : "",
                amount = thing != null ? thing.amount : 0,
                tooltip = thing != null ? thing.title : "",
                tag = thing != null ? thing.instance : null,
                interactive = thing != null,
            });
        }
    }

    function find(instance) {
        foreach (thing in things) {
            if (thing.instance == instance) {
                return thing;
            }
        }

        return null;
    }

    // A double click adds one piece.
    function clicked(tile) {
        local now = getTickCount();
        local isDouble = tile.tag == clickedInstance && now - clickedAt < 400;
        clickedInstance = isDouble ? "" : tile.tag;
        clickedAt = now;
        local changed = chosen != tile.tag;
        chosen = tile.tag;
        showChosen(changed);

        if (isDouble) {
            view.add(chosen, 1);
        }
    }

    function showChosen(changed) {
        local thing = find(chosen);
        if (thing == null) {
            chosen = "";
        }

        foreach (tile in grid.children) {
            tile.set({ selected = chosen != "" && tile.tag == chosen });
        }

        title.set({
            text = thing != null ? thing.title : tr("Choose what you want to give"),
            color = thing != null ? UiTheme.flatText : UiTheme.flatDim,
        });
        amountInput.set({ max = thing != null ? thing.amount : 1, enabled = thing != null });
        amountInput.setValue(changed ? 1 : amountInput.value);
        giveButton.set({ enabled = thing != null });
    }

    function give() {
        if (chosen != "") {
            view.add(chosen, amountInput.value);
        }
    }

    function giveGold() {
        view.offer(PlayerGoldInstance, goldInput.value);
    }
}
