// The view "Characters": data, behaviours, routine, and dialogues and missions of a character.
import { fill, h, options } from "../dom.js";
import { live, onLive } from "../live.js";
import { loadCatalog, waiting } from "../npc/catalog.js";
import { openEditor } from "../npc/editor.js";
import { matches } from "../words.js";

function open(host, params) {
    let editor = null;
    let key = "";
    let drawn = "";
    const search = h("input", { type: "search", placeholder: tr("Search a name or a profession"), "aria-label": tr("Search"), oninput: () => drawList(true) });
    const kind = h("select", { "aria-label": tr("Which"), onchange: () => drawList(true) }, options([["", tr("All of them")], ["own", tr("Own only")]]));
    const list = h("ul", { class: "list" });
    const content = h("div", { class: "content" });
    fill(host, h("div", { class: "split" }, h("aside", { class: "side" }, h("div", { class: "side-head" }, search, kind, h("button", { onclick: () => { location.hash = "#/map"; } }, tr("A new character is placed on the map"))), list), content));

    function drawList(isForced = false) {
        const npcs = [...(live.state?.npcs ?? []), ...waiting()].filter(npc => (!search.value || matches(search.value, npc.name, npc.label)) && (kind.value !== "own" || npc.isOwn));
        // Only names matter here: positions change every second and would steal the scroll and the focus.
        const text = key + npcs.map(npc => npc.key + npc.name + npc.label).join();
        if (text === drawn && !isForced) return;
        drawn = text;
        const scroll = list.scrollTop;
        fill(list, npcs.sort((a, b) => a.name.localeCompare(b.name, document.documentElement.lang)).map(npc => h("li", {}, h("button", {
            "aria-current": npc.key === key ? "true" : null,
            onclick: () => { location.hash = "#/characters/" + encodeURIComponent(npc.key); },
        }, h("span", { class: "dot", style: { background: npc.color } }), h("span", { class: "name" }, npc.name), h("span", { class: "muted" }, npc.isWaiting ? tr("summoned") : npc.isOwn ? tr("own one") : ""), h("span", { class: "sub" }, npc.label)))));
        list.scrollTop = scroll;
    }

    async function show([wanted, tab]) {
        editor?.close();
        editor = null;
        key = wanted ?? "";
        drawList();
        list.querySelector("[aria-current]")?.scrollIntoView({ block: "nearest" });
        if (!key) {
            fill(content, h("div", { class: "page" }, h("h1", {}, tr("Characters")), h("p", { class: "muted" }, tr("Choose a character from the list. Changes work right after saving, without a restart of the server."))));
            return;
        }
        fill(content, h("p", { class: "page muted" }, tr("Loading...")));
        const opened = key;
        const catalog = await loadCatalog(true).catch(() => null);
        if (opened !== key) return;
        editor = openEditor(content, key, tab, catalog);
    }

    loadCatalog().then(() => drawList(), () => {});
    const stop = onLive(() => drawList());
    show(params);
    return { close: () => { stop(); editor?.close(); }, params: show, isDirty: () => editor?.isDirty() ?? false };
}

export const npcs = { title: tr("Characters"), open };
