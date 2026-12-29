// A content view: tabs at the top, below them the list of things and the form of the chosen one. Missions, crafting, items
// and rules are only descriptions of tabs.
import { attempt, confirmed, dialog, field, fill, h, tabs } from "../dom.js";
import { loadCatalog } from "../npc/catalog.js";
import { openFlyout } from "../ui/flyout.js";
import { icon } from "../ui/icons.js";
import { matches } from "../words.js";
import { loadEntries, saveEntry } from "./api.js";
import { entryForm } from "./entryForm.js";
import { ID_PATTERN, codeFrom, freeCode } from "./ids.js";

/**
 * A tab: { id, title, path, section, type or schema(catalog, entry), groups, nameOf, subOf, about,
 * isWhole: the whole section is one form; isFixed: its things cannot be added, renamed or removed; make: how a new thing is made;
 * form(json, context, tools): an own form; rows(entries, shown): an own layout of the list; filter(entries, redraw): an
 * additional choice above it }.
 */
export function deck({ title, base, tabs: list }) {
    return { title, open: (host, params) => openDeck(host, params, { title, base, list }) };
}

function openDeck(host, params, { title, base, list }) {
    let tab = null;
    let entries = [];
    let editor = null;
    let id = "";
    let catalog = null;
    let isClosed = false;
    const bar = h("div");
    const body = h("div", { style: { minHeight: 0 } });
    fill(host, h("div", { class: "deck" }, h("header", {}, h("h1", {}, title), bar), body));

    const extra = h("div", { hidden: true });
    const search = h("input", { type: "search", placeholder: tr("Search"), "aria-label": tr("Search"), oninput: drawList });
    const items = h("ul", { class: "list" });
    const content = h("div", { class: "content" });
    const link = (to, thing = "") => `#/${base}/${to}${thing && "/" + encodeURIComponent(thing)}`;
    const nameOf = entry => tab.nameOf?.(entry) || entry.id;

    function drawTabs() {
        if (list.length === 1) return;
        fill(bar, tabs(list.map(item => [item.id, item.title]), tab.id, next => { location.hash = link(next); }));
    }

    // The code always stands first, unless the name already shows it.
    function secondLine(entry) {
        const about = tab.subOf?.(entry, catalog) ?? "";
        const isShown = nameOf(entry).includes(entry.id) || about.includes(entry.id);
        return [isShown ? "" : entry.id, about].filter(text => text !== "").join(", ");
    }

    function drawList() {
        const shown = entries.filter(entry => !search.value || matches(search.value, entry.id, nameOf(entry), tab.subOf?.(entry, catalog), tab.textOf?.(entry)));
        const rows = tab.rows?.(entries, shown) ?? shown.sort((a, b) => nameOf(a).localeCompare(nameOf(b), document.documentElement.lang)).map(entry => ({ entry, depth: 0 }));
        fill(items, rows.map(row => row.entry ? h("li", {}, h("button", {
            type: "button", class: row.depth > 0 ? "answer" : null, style: { paddingLeft: 12 + row.depth * 18 + "px" }, "aria-current": row.entry.id === id ? "true" : null, onclick: () => { location.hash = link(tab.id, row.entry.id); },
        }, h("span"), h("span", { class: "name" }, nameOf(row.entry)), h("span", { class: "muted" }, row.entry.isBase ? tr("from the game") : ""), h("span", { class: "sub" }, secondLine(row.entry)), tab.badgesOf && h("span", { class: "marks" }, tab.badgesOf(row.entry))))
            : h("li", { class: "person" }, row.title)),
        rows.length === 0 && h("li", { class: "muted", style: { padding: "12px" } }, entries.length === 0 ? tr("There is nothing here yet.") : tr("Nothing matches.")));
    }

    async function load() {
        const wanted = tab;
        const [own, ready, words] = await Promise.all([loadEntries(tab), tab.readBase?.() ?? [], loadCatalog(true)]);
        if (isClosed || wanted !== tab) return false;
        catalog = words;
        const taken = new Set(own.map(entry => entry.id.toUpperCase()));
        entries = [...own.filter(entry => tab.isWhole || entry.id !== ""), ...ready.filter(entry => !taken.has(entry.id.toUpperCase()))];
        return true;
    }

    function drawFilter() {
        extra.hidden = !tab.filter;
        if (tab.filter) fill(extra, tab.filter(entries, drawList));
    }

    async function show([wantedTab, wantedId = ""]) {
        // "+{…}" starts a new thing with ready content.
        const preset = wantedId.startsWith("+") ? JSON.parse(wantedId.slice(1)) : null;
        if (preset) wantedId = "";
        const next = list.find(item => item.id === wantedTab) ?? list[0];
        const isOther = next !== tab;
        const wasOther = id !== wantedId;
        id = wantedId;
        if (isOther) {
            tab = next;
            editor = null;
            search.value = "";
            drawTabs();
            fill(body, h("p", { class: "page muted" }, tr("Loading...")));
            if (!await attempt(async () => ({ isLoaded: await load() })) || isClosed || next !== tab || !catalog) return;
            fill(body, tab.isWhole ? content : h("div", { class: "split" }, h("aside", { class: "side" }, h("div", { class: "side-head" }, tab.make && !tab.make.isListed && h("button", { type: "button", class: "primary", onclick: event => create(event.currentTarget) }, icon("add"), tab.make.title), extra, search), items), content));
            drawFilter();
            content.style.height = tab.isWhole ? "100%" : "";
            content.style.overflow = "auto";
        }
        if (isOther || wasOther) openEntry();
        if (preset) {
            history.replaceState(null, "", link(tab.id));
            await create(null, preset);
        }
    }

    function openEntry() {
        editor = null;
        drawList();
        const entry = tab.isWhole ? entries[0] ?? { path: tab.path, id: "", json: tab.empty ?? {}, version: "" } : entries.find(item => item.id === id);
        content.scrollTop = 0;
        if (!entry) {
            fill(content, h("div", { class: "page" }, h("p", { class: "muted" }, id ? tr("This no longer exists.") : tab.hint ?? tr("Choose something from the list."))));
            return;
        }
        items.querySelector("[aria-current]")?.scrollIntoView({ block: "nearest" });
        const actions = tab.isWhole || tab.isFixed || entry.isBase ? [] : [
            entry.version && ["copy", tr("Duplicate"), duplicate], entry.version && !tab.make?.isPicked && ["rename", tr("Change the id"), rename], ["trash", tr("Remove"), remove, "danger"],
        ].filter(Boolean);
        editor = entryForm(content, entry, tab, { catalog, actions, heading: !tab.isWhole, tools: { entries: () => entries, create: preset => create(null, preset) }, onSaved: saved => {
            entries = [...entries.filter(item => item.id !== saved.id && item !== entry), saved];
            if (!tab.isWhole && !entry.version) openEntry();
            else drawList();
            drawFilter();
        } });
    }

    /** A new thing lives on the page until it is saved: the game would not take an empty one. */
    function add(newId, json) {
        if (entries.some(entry => entry.id.toLowerCase() === newId.toLowerCase() && !entry.isBase)) {
            attempt(() => Promise.reject(new Error(tr`'${newId}' already exists.`)));
            return;
        }
        entries = [...entries.filter(entry => entry.id !== newId), { path: tab.path, id: newId, json, version: "" }];
        editor?.leave();
        location.hash = link(tab.id, newId);
        if (id === newId) openEntry();
    }

    async function askName(heading, name = "", newId = "") {
        const idInput = h("input", { name: "id", required: true, pattern: ID_PATTERN, value: newId });
        const nameInput = h("input", { name: "name", required: true, value: name, oninput: () => { idInput.value = codeFrom(nameInput.value, tab.section); } });
        const values = await dialog(heading, [field(tr("Name"), nameInput), field("Id", idInput, tr("Other things refer to it and the database remembers it. Plain letters, digits and '_', as in the game: ITMI_, DIA_, MIS_."))], { confirm: tr("Next") });
        return values && { id: values.id.trim(), name: values.name.trim() };
    }

    async function create(button, preset = null) {
        if (editor?.isDirty() && !confirm(tr("Unsaved changes will be lost. Continue?"))) return;
        if (tab.make.ask) {
            const made = await tab.make.ask({ button, preset, entries });
            if (made && !isClosed) add(made.id, made.json);
            return;
        }
        if (tab.make.isPicked) {
            openFlyout(button, Object.entries(catalog[tab.make.source]).filter(([key]) => !entries.some(entry => entry.id === key)).map(([key, name]) => ({ id: key, name })), { free: tr("Use"), choose: picked => add(picked, tab.make.start("")) });
            return;
        }
        const values = await askName(tab.make.title);
        if (values) add(values.id, tab.make.start(values.name, values.id));
    }

    const withId = (json, newId) => "id" in json ? { ...json, id: newId } : json;

    async function duplicate(entry) {
        if (tab.make?.isPicked) {
            openFlyout(content.querySelector("button"), Object.entries(catalog[tab.make.source]).map(([key, name]) => ({ id: key, name })), { free: tr("Use"), placeholder: tr("To which item should it be copied?"), choose: picked => add(picked, structuredClone(entry.json)) });
            return;
        }
        const values = await askName(tr("Copy"), nameOf(entry) + " 2", freeCode(entries.map(known => known.id), entry.id));
        if (values) add(values.id, tab.make.rename(withId(structuredClone(entry.json), values.id), values.name));
    }

    async function rename(entry) {
        const values = await dialog(tr("Change the id"), field("Id", h("input", { name: "id", required: true, pattern: ID_PATTERN, value: entry.id }), tr("Players and other things remember the old id. If something uses it, the game will refuse to save and say what.")), { confirm: tr("Change") });
        const newId = values?.id.trim();
        if (!newId || newId === entry.id) return;
        const result = await attempt(() => saveEntry(entry, tab.section, newId, withId(entry.json, newId)), tr("The id was changed."));
        if (!result) return;
        entries = [...entries.filter(item => item.id !== entry.id), result.entry];
        editor.leave();
        location.hash = link(tab.id, newId);
    }

    async function remove(entry) {
        if (entry.version) {
            if (!await confirmed(tr`Remove '${nameOf(entry)}'?`, tr("It disappears from the world right away. The previous version stays in player-data/panel-backups on the server."), tr("Remove"))) return;
            if (!await attempt(() => saveEntry(entry, tab.section, entry.id, null), tr("Removed."))) return;
        }
        editor.leave();
        entries = entries.filter(item => item.id !== entry.id);
        location.hash = link(tab.id);
        if (tab.readBase) await attempt(load).then(drawList);
    }

    show(params);
    return { params: show, close: () => { isClosed = true; }, isDirty: () => editor?.isDirty() ?? false };
}
