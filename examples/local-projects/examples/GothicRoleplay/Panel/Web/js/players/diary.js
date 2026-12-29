// The tab "Diary": everything that has changed in the character, the newest at the top.
import { get } from "../api.js";
import { attempt, fill, h, options } from "../dom.js";
import { gameName, technical } from "../npc/catalog.js";
import { when } from "../words.js";
import { nothing, table } from "./sheet.js";
import { filters, kinds, signed, sourceText } from "./words.js";

const PAGE = 100;

/** item: only the history of this item. */
export function diaryTab(player, item, showAll) {
    const rows = [];
    let last = 0;
    let kind = item ? "item" : "";
    const host = h("div", { class: "form" });
    const more = h("button", { hidden: true, onclick: load }, tr("Older"));
    const choice = h("select", { "aria-label": tr("Kind"), class: "narrow", onchange: () => { kind = choice.value; restart(); } }, options(filters));
    const head = item
        ? h("div", { class: "row" }, h("span", { class: "chip" }, technical(item, gameName("items", item))), h("button", { onclick: showAll }, tr("Whole diary")))
        : h("div", { class: "row" }, choice);
    load();
    return h("div", { class: "form" }, head, host, h("div", {}, more));

    function restart() {
        rows.length = 0;
        last = 0;
        load();
    }

    async function load() {
        const asked = kind;
        const result = await attempt(() => get("player/diary", { key: player.key, kinds: asked, subject: item, before: last || "" }));
        if (!result || asked !== kind) return;
        rows.push(...result.entries.map(row));
        last = result.entries.at(-1)?.id ?? last;
        more.hidden = result.entries.length < PAGE;
        fill(host, rows.length === 0
            ? nothing(tr("Nothing here yet. The diary is kept since this version of the server, with a database."))
            : table([tr("When"), tr("What"), "", tr("Difference"), tr("Now"), tr("Why")], rows));
    }
}

function row(entry) {
    const [name, describe, shape] = kinds[entry.kind] ?? [entry.kind, id => id, "value"];
    return h("tr", {},
        h("td", { class: "muted nowrap" }, when(entry.at)),
        h("td", { class: "muted" }, name),
        h("td", { class: "breaking" }, entry.subject && describe(entry.subject)),
        h("td", { class: "number " + (entry.change < 0 ? "error" : "good") }, changeText(entry, shape)),
        h("td", { class: "number muted" }, shape === "amount" || shape === "value" ? entry.result : ""),
        h("td", {}, sourceText(entry.source, entry.detail)));
}

function changeText(entry, shape) {
    if (!shape) return "";
    if (shape === "switch") return entry.result > 0 ? tr("yes") : tr("no");
    return signed(entry.change);
}
