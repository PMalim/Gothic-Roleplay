// What the player puts on both sides of a trade, and its price.
class TradeDeal {
    view = null;
    gold = 0;
    price = 0;
    isBuying = true;
    title = null;
    total = null;
    amountInput = null;
    button = null;

    constructor(owner, parent) {
        view = owner.weakref();
        local part = this;
        title = parent.add(UiText({ align = "center", color = UiTheme.flatTitle }));
        local row = parent.add(UiRow({ gap = 10 }));

        total = row.add(UiText({ flex = 1, color = UiTheme.flatValue }));
        amountInput = row.add(UiNumber({
            flat = true,
            w = 84,
            min = 1,
            max = 1,
            value = 1,
            tooltip = tr("How many"),
            onChange = @(input, value) part.refresh(),
            onSubmit = @(input, text) part.view.trade(),
        }));
        button = row.add(UiFlatButton({
            w = 150,
            h = 30,
            onClick = @(button) part.view.trade(),
        }));
    }

    function show(offer, buys, heroGold, changed) {
        gold = heroGold;
        isBuying = buys;
        price = offer != null ? offer.price : 0;
        title.set({ text = offer != null ? offer.title : tr("Choose an item") });
        amountInput.set({ max = offer != null ? uiMax(1, offer.amount) : 1, enabled = offer != null });
        amountInput.setValue(changed ? 1 : amountInput.value);
        refresh();
    }

    function refresh() {
        local cost = price * amountInput.value;
        local canPay = !isBuying || cost <= gold;
        button.set({ text = isBuying ? tr("Buy") : tr("Sell"), enabled = price > 0 && canPay });
        total.set({
            text = price > 0 ? tr("Total: ") + cost + tr(" gold") : "",
            color = canPay ? UiTheme.flatValue : UiTheme.flatDim,
        });
    }
}
