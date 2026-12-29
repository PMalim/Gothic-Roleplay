// One market: its name, the list of goods with refill times and the dialogues that open it.
import { loadEntries } from "../content/api.js";
import { DIALOGUES, namedIn, ownersOf, whoText } from "../dialogues/book.js";
import { dialogueCard, newDialogueHref } from "../dialogues/links.js";
import { attempt, fill, h } from "../dom.js";
import { bind } from "../form/binding.js";
import { numberInput } from "../form/controls.js";
import { objectForm, typed } from "../form/schema.js";
import { amountInput, thingLine } from "../form/thingLine.js";
import { icon } from "../ui/icons.js";

const TYPE = typed("MarketDefinition");
const DEFAULT_MINUTES = 60;
const section = (title, hint, ...content) => h("section", { class: "block" }, h("header", {}, h("h3", {}, title)), hint && h("div", { class: "hint" }, hint), content);

export function marketForm(json, context, { entry }) {
    const goods = goodsEditor(json, context, context.catalog.marketStates[entry.id] ?? {});
    const settings = { ...context, changed: () => { goods.showDefault(); context.changed(); } };
    return h("div", { class: "form" },
        section(tr("Market"), null, objectForm(TYPE, json, settings, { only: ["name", "restockMinutes", "buys", "field", "community"] })),
        section(tr("Goods"), tr("How many lie there at the start and after how many real minutes since the first purchase the full number returns. Empty time: as for the whole market."), goods.host),
        section(tr("Dialogues that open it"), tr("The player sees the market after a dialogue with the action 'Open the market'. Who can buy here and when is said by the requirements of that dialogue."), openersOf(entry)));
}

function goodsEditor(json, context, states) {
    const rows = Object.entries(json.items ?? {}).map(([id, item]) => ({ id, amount: 1, ...item }));
    const host = h("div", { class: "rows" });
    const minutes = new Set();

    function store() {
        json.items = Object.fromEntries(rows.filter(row => row.id).map(({ id, amount, minutes: own }) => [id, { amount, ...(own ? { minutes: own } : {}) }]));
        context.changed();
    }

    function showDefault() {
        for (const input of minutes) input.placeholder = json.restockMinutes ?? DEFAULT_MINUTES;
    }

    /** What lies on the shelf now, when somebody has bought something. */
    function stateOf(id) {
        const state = states[id];
        return state && h("span", { class: "muted" }, tr`now ${state.amount}, full in ${state.minutes} min`);
    }

    function rowForm(row, index) {
        const time = numberInput(bind(row, "minutes", store), { isWhole: true, label: tr("Returns after (min)") });
        time.min = 1;
        minutes.add(time);
        const amount = amountInput(bind(row, "amount", store), { unit: "szt." });
        amount.querySelector("input").min = 1;
        const taken = () => rows.filter(other => other !== row).map(other => other.id);
        return h("div", { class: "rule" },
            h("div", { class: "value" }, thingLine(bind(row, "id", store), "items", { taken }, amount,
                h("span", { class: "amount" }, h("span", { class: "muted" }, tr("returns after")), time, h("span", { class: "muted" }, "min")), stateOf(row.id))),
            h("div", { class: "tools" }, h("button", { type: "button", class: "quiet icon-only", "aria-label": tr`Remove: ${row.id ?? tr("new goods")}`, onclick: () => { rows.splice(index, 1); store(); draw(); } }, icon("close"))));
    }

    function add() {
        rows.push({ amount: 1 });
        draw();
        [...host.querySelectorAll(".rule .combo")].at(-1).click();
    }

    function draw() {
        minutes.clear();
        fill(host, rows.map(rowForm), rows.length === 0 && h("p", { class: "muted", style: { margin: 0 } }, tr("There is nothing here for now.")),
            h("div", {}, h("button", { type: "button", class: "small", onclick: add }, icon("add"), tr("Add goods"))));
        showDefault();
    }

    draw();
    return { host, showDefault };
}

function openersOf(entry) {
    const host = h("div", { class: "rows" }, h("p", { class: "muted" }, tr("Loading...")));
    if (!entry.version) return fill(host, h("p", { class: "muted", style: { margin: 0 } }, tr("Save the market, then you can add a dialogue that opens it.")));

    attempt(async () => {
        const dialogues = await loadEntries(DIALOGUES);
        const opening = dialogues.filter(dialogue => namedIn(dialogue.json, "market").some(id => id.toLowerCase() === entry.id.toLowerCase()));
        fill(host, opening.map(dialogue => dialogueCard(dialogue, whoText(ownersOf(dialogues, dialogue)))),
            opening.length === 0 && h("p", { class: "muted", style: { margin: 0 } }, tr("Nobody opens it yet, so players will not get here.")),
            h("div", {}, h("button", { type: "button", class: "small", onclick: () => { location.hash = newDialogueHref({ player: tr("Show me your goods."), do: { market: entry.id } }); } }, icon("add"), tr("Add a dialogue that opens it"))));
        return {};
    }).then(result => { if (!result) fill(host, h("p", { class: "muted" }, tr("The dialogues could not be loaded."))); });
    return host;
}
