// One side of the trade window: a grid of items with a scroll.
TradeColumns <- 5;
TradeRows <- 4;

class TradeSide {
    view = null;
    buys = false;
    caption = null;
    grid = null;
    offers = null;
    signature = null;
    clickedInstance = "";
    clickedAt = 0;

    constructor(owner, parent, isBuying) {
        view = owner.weakref();
        buys = isBuying;
        offers = [];

        local column = parent.add(UiPanel({ flex = 1, gap = 8, scroll = "none" }));
        caption = column.add(UiText({ align = "center", color = UiTheme.flatValue }));
        grid = column.add(UiGrid({
            columns = TradeColumns,
            gap = 6,
            h = heightFor(68),
            responsive = {
                medium = { h = heightFor(60) },
                small = { h = heightFor(54) },
            },
        }));
    }

    function heightFor(tile) {
        return TradeRows * tile + (TradeRows - 1) * 6 + 6;
    }

    function show(title, list) {
        caption.set({ text = title });
        local current = tradeSignature(list);
        if (current == signature) {
            return false;
        }

        signature = current;
        offers = list;
        fill();
        return true;
    }

    function fill() {
        local part = this;
        local rows = (offers.len() + TradeColumns - 1) / TradeColumns;
        local places = uiMax(TradeRows, rows) * TradeColumns;

        while (grid.children.len() > places) {
            grid.children.top().destroy();
        }

        while (grid.children.len() < places) {
            grid.add(UiFlatItem(playerBox(68, 60, 54, {
                onClick = @(tile) part.clicked(tile),
            })));
        }

        foreach (i, tile in grid.children) {
            local offer = i < offers.len() ? offers[i] : null;

            tile.set({
                instance = offer != null ? offer.instance : "",
                amount = offer != null ? offer.amount : 0,
                badge = offer != null ? offer.price.tostring() : "",
                tooltip = offer != null ? offer.title : "",
                tag = offer != null ? offer.instance : null,
                interactive = offer != null,
            });
        }
    }

    function find(instance) {
        foreach (offer in offers) {
            if (offer.instance == instance) {
                return offer;
            }
        }

        return null;
    }

    function mark(instance) {
        foreach (tile in grid.children) {
            tile.set({ selected = instance != "" && tile.tag == instance });
        }
    }

    function clicked(tile) {
        local now = getTickCount();
        local isDouble = tile.tag == clickedInstance && now - clickedAt < 400;
        clickedInstance = isDouble ? "" : tile.tag;
        clickedAt = now;
        view.select(buys, tile.tag);

        if (isDouble) {
            view.trade();
        }
    }
}
