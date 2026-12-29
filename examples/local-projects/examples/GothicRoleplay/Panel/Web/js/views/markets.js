// The view "Markets": what can be bought, after what time it returns and how prices are counted.
import { deck } from "../content/deck.js";
import { marketForm } from "../markets/form.js";
import { nameIn } from "../npc/catalog.js";

const itemsOf = entry => Object.keys(entry.json.items ?? {});

export const markets = deck({ title: tr("Markets"), base: "markets", tabs: [
    {
        id: "list", title: tr("Markets"), path: "markets.json", section: "markets", type: "MarketDefinition",
        hint: tr("A market has its own list of goods and a time after which what somebody bought returns. The player gets to it through a dialogue with the action 'Open the market'. Choose a market from the list or add a new one."),
        nameOf: entry => entry.json.name, subOf: entry => tr`${entry.id}, goods: ${itemsOf(entry).length}`,
        textOf: entry => itemsOf(entry).map(id => `${id} ${nameIn("items", id)}`).join(" "),
        form: marketForm,
        make: { title: tr("New market"), start: name => ({ name, restockMinutes: 60, items: {} }), rename: (json, name) => ({ ...json, name }) },
    },
    { id: "prices", title: tr("Prices"), path: "settings.json", section: "trade", type: "TradeRules", isWhole: true },
] });
