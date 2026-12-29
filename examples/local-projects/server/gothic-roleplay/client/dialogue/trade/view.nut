// The trade window: both sides, the balance and the buttons.
class TradeView {
    message = null;
    heading = null;
    goods = null;
    belongings = null;
    deal = null;
    isBuying = true;
    chosen = "";
    refreshAt = 0;

    constructor(window) {
        local card = window.add(UiCard({
            w = 830,
            padding = 22,
            gap = 10,
            scroll = "none",
            responsive = {
                medium = { w = 740, padding = 20 },
                small = { w = 670, padding = 16, gap = 6 },
            },
        }));

        heading = card.add(UiText({ align = "center", color = UiTheme.flatTitle }));
        card.add(UiOrnament({ mark = UiTheme.texCoins, markSize = 18 }));
        local sides = card.add(UiRow({ gap = 24 }));
        goods = TradeSide(this, sides, true);
        belongings = TradeSide(this, sides, false);
        card.add(UiOrnament());
        deal = TradeDeal(this, card);

        local owner = window.weakref();
        card.add(UiFlatButton({
            text = tr("End trade"),
            h = 30,
            tag = owner,
            onClick = @(button) button.tag.close(),
        }));
    }

    function show(state) {
        message = state;
        heading.set({ text = message.name });
        refresh();
    }

    function refresh() {
        refreshAt = getTickCount() + 300;
        if (message == null) {
            return;
        }

        local gold = tr("Your things (gold: ") + message.gold + ")";
        local goodsChanged = goods.show(tr("Goods"), tradeGoods(message));
        local belongingsChanged = belongings.show(gold, tradeWanted(message));

        if (goodsChanged || belongingsChanged || deal.gold != message.gold) {
            showChosen(false);
        }
    }

    function side() {
        return isBuying ? goods : belongings;
    }

    function select(buys, instance) {
        local changed = buys != isBuying || instance != chosen;
        isBuying = buys;
        chosen = instance;
        showChosen(changed);
    }

    function showChosen(changed) {
        local offer = side().find(chosen);
        if (offer == null) {
            chosen = "";
        }

        goods.mark(isBuying ? chosen : "");
        belongings.mark(isBuying ? "" : chosen);
        deal.show(offer, isBuying, message != null ? message.gold : 0, changed);
    }

    function trade() {
        if (chosen != "" && deal.button.isEnabled()) {
            CSharpProtocol.send(TradeRequestMessage(isBuying, chosen, deal.amountInput.value));
        }
    }
}
