// The view "Journal": the chat of the game and acts from the panel.
import { get } from "../api.js";
import { fill, h, options } from "../dom.js";
import { speech } from "../words.js";

function open(host) {
    let last = 0;
    let isOpen = true;
    let timer = null;
    const rows = h("tbody");
    const kind = h("select", { "aria-label": tr("Kind"), style: { width: "auto" }, onchange: filter }, options([["", tr("Everything")], ["chat", tr("Chat")], ["admin", tr("Panel")]]));
    fill(host, h("div", { class: "page" }, h("div", { class: "row" }, h("h1", {}, tr("Journal")), h("span", { class: "space" }), kind),
        h("p", { class: "muted" }, tr("Since the server started, the newest at the top. The full history of the panel is in the server log.")), h("table", { class: "log" }, rows)));

    function filter() {
        for (const row of rows.children) row.hidden = kind.value !== "" && (row.dataset.kind === "admin") !== (kind.value === "admin");
    }

    async function load() {
        try {
            const { entries } = await get("log", { after: last });
            for (const entry of entries) {
                last = entry.id;
                rows.prepend(h("tr", { "data-kind": entry.kind }, h("td", {}, new Date(entry.at).toLocaleTimeString(document.documentElement.lang)), h("td", {}, speech[entry.kind] ?? entry.kind), h("td", {}, entry.who), h("td", {}, entry.text)));
            }
            filter();
        } catch {
            // The header already says that the server is gone.
        }
        if (isOpen) timer = setTimeout(load, 2000);
    }

    load();
    return { close: () => { isOpen = false; clearTimeout(timer); } };
}

export const journal = { title: tr("Journal"), open };
