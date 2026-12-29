// One side of the trade: the face, the name, the consent, the offered gold and things.
ExchangeOfferColumns <- 5;
ExchangeOfferRows <- 2;
ExchangeAgreed <- [136, 176, 112, 255];

class ExchangePerson {
    view = null;
    isHero = false;
    head = null;
    name = null;
    relation = null;
    consent = null;
    gold = null;
    grid = null;
    signature = null;

    constructor(owner, parent, hero) {
        view = owner.weakref();
        isHero = hero;

        local column = parent.add(UiPanel({ flex = 1, gap = 10, scroll = "none" }));
        local row = column.add(UiRow({ gap = 14, scroll = "none" }));
        head = row.add(PlayerListHead({
            w = 80,
            h = 80,
            own = hero,
            responsive = { small = { w = 64, h = 64 } },
        }));

        local texts = row.add(UiPanel({ flex = 1, gap = 4, scroll = "none" }));
        name = texts.add(UiText({ color = UiTheme.flatTitle }));
        relation = texts.add(UiText({ color = UiTheme.flatDim }));
        consent = texts.add(UiText({ color = UiTheme.flatDim }));
        addGold(texts);
        addGrid(column);
    }

    function addGold(parent) {
        local row = parent.add(UiRow({ gap = 6, scroll = "none" }));
        row.add(UiFlatItem({ w = 24, h = 24, plain = true, interactive = false, instance = PlayerGoldInstance }));
        gold = row.add(UiText({ flex = 1, color = UiTheme.flatValue }));
    }

    function addGrid(parent) {
        grid = parent.add(UiGrid({
            columns = ExchangeOfferColumns,
            gap = 6,
            h = heightFor(68),
            responsive = {
                medium = { h = heightFor(60) },
                small = { h = heightFor(54) },
            },
        }));
        fill([]);
    }

    function heightFor(tile) {
        return ExchangeOfferRows * tile + (ExchangeOfferRows - 1) * 6 + 6;
    }

    function showPerson(person) {
        local known = person.relation();
        head.file = playerListFace(person);
        name.set({ text = person.name() });
        relation.set({ text = isHero ? tr("You") : (playerRelationIsStranger(known.id) ? "" : known.title) });
    }

    function show(things, hasAgreed) {
        consent.set({
            text = consentText(hasAgreed),
            color = hasAgreed ? ExchangeAgreed : UiTheme.flatDim,
        });
        gold.set({ text = exchangeGoldOf(things) + tr(" gold") });

        local goods = exchangeWithoutGold(things);
        local current = exchangeSignature(goods);
        if (current != signature) {
            signature = current;
            fill(goods);
        }
    }

    function consentText(hasAgreed) {
        if (isHero) {
            return hasAgreed ? tr("You agree to the trade") : tr("You have not agreed yet");
        }

        return hasAgreed ? tr("Agrees to the trade") : tr("Is still thinking");
    }

    function fill(goods) {
        local part = this;
        local rows = (goods.len() + ExchangeOfferColumns - 1) / ExchangeOfferColumns;
        local places = uiMax(ExchangeOfferRows, rows) * ExchangeOfferColumns;
        while (grid.children.len() > places) {
            grid.children.top().destroy();
        }

        while (grid.children.len() < places) {
            grid.add(UiFlatItem(playerBox(68, 60, 54, {
                onClick = @(tile) part.clicked(tile),
            })));
        }

        foreach (i, tile in grid.children) {
            local thing = i < goods.len() ? goods[i] : null;
            tile.set({
                instance = thing != null ? thing.instance : "",
                amount = thing != null ? thing.amount : 0,
                tooltip = thing != null ? thing.title + (isHero ? tr(" (click: take back)") : "") : "",
                interactive = thing != null,
            });
        }
    }

    function clicked(tile) {
        if (isHero && tile.instance != "") {
            view.offer(tile.instance, 0);
        }
    }
}
