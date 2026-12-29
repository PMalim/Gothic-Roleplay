// The tab "Items": what the character has and where it comes from.
import { fill, h } from "../dom.js";
import { bind } from "../form/binding.js";
import { entityInput } from "../form/entity.js";
import { matches } from "../words.js";
import { nothing, numberField, table } from "./sheet.js";
import { sourceText } from "./words.js";

const MOST = 1000;
const SHOWN = 3;

export function itemsTab(player, origins, change, showHistory) {
    if (!player.hasItems) return nothing(tr("This character has not entered the game yet, so it has nothing."));
    const host = h("div");
    const search = h("input", { type: "search", placeholder: tr("Search an item"), "aria-label": tr("Search an item"), oninput: draw });
    draw();
    return h("div", { class: "form" }, giving(player, change), h("div", { class: "searching" }, search), host);

    function draw() {
        const shown = player.items.filter(item => matches(search.value, item.id, item.name));
        fill(host, shown.length === 0 ? nothing(tr("Empty.")) : table([tr("Item"), tr("Amount"), tr("Where from"), ""], shown.map(row)));
    }

    function row(item) {
        const own = origins.filter(origin => origin.item === item.id);
        return h("tr", {},
            h("td", {}, item.name, player.gear.includes(item.id) && h("span", { class: "badge strong beside" }, tr("worn")), h("div", { class: "hint mono" }, item.id)),
            h("td", {}, numberField(tr`Amount: ${item.name}`, item.amount, value => change("item", { item: item.id, value }), { min: 0, max: Math.max(MOST, item.amount) })),
            h("td", {}, h("div", { class: "origins" }, gains(item, own))),
            h("td", {}, h("div", { class: "row tight" },
                own.length > 0 && h("button", { class: "small", onclick: () => showHistory(item.id) }, tr("History")),
                h("button", { class: "small danger", onclick: () => change("item", { item: item.id, value: 0 }) }, tr("Take away")))));
    }
}

/** From the latest source. What came before the diary was kept has no source. */
function gains(item, origins) {
    const gained = origins.filter(origin => origin.gained > 0);
    const known = origins.reduce((sum, origin) => sum + origin.gained - origin.lost, 0);
    const lines = gained.slice(0, SHOWN).map(origin => h("div", {}, h("span", { class: "gain" }, `+${origin.gained}`), sourceText(origin.source, origin.detail)));
    if (gained.length > SHOWN) lines.push(h("div", { class: "hint" }, tr`and ${gained.length - SHOWN} more`));
    if (known < item.amount) lines.push(h("div", { class: "hint" }, tr`${item.amount - known} from before the diary`));
    return lines;
}

function giving(player, change) {
    const given = {};
    const amount = h("input", { type: "number", class: "value", min: 1, max: MOST, value: 1, "aria-label": tr("How much") });
    return h("div", { class: "row" },
        h("div", { class: "giving" }, entityInput(bind(given, "id", () => {}), "items", { empty: tr("Choose an item") })),
        amount,
        h("button", { class: "primary", onclick: () => {
            if (!given.id || !amount.reportValidity()) return;
            const owned = player.items.find(item => item.id === given.id.toUpperCase())?.amount ?? 0;
            change("item", { item: given.id, value: owned + Number(amount.value) });
        } }, tr("Give")));
}
