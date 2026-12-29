// A list with a search box, sliding out from under a button. Arrows and Enter choose, Esc closes.
import { fill, h } from "../dom.js";
import { matches } from "../words.js";

const LIMIT = 200;
let opened = null;

function place(box, anchor) {
    const at = anchor.getBoundingClientRect();
    const height = box.offsetHeight;
    const below = innerHeight - at.bottom - 12;
    box.style.left = Math.max(8, Math.min(at.left, innerWidth - box.offsetWidth - 8)) + "px";
    box.style.top = Math.max(8, height <= below || below > at.top ? Math.min(at.bottom + 4, innerHeight - height - 8) : at.top - height - 4) + "px";
}

/**
 * entries: [{ id, name, side, help, group, words }]. choose(id, entry) gets the choice.
 * isMulti: the list stays open. chosen(): the set of chosen ids. free: a text not on the list, e.g. "Use".
 */
export function openFlyout(anchor, entries, { choose, isMulti = false, chosen = () => new Set(), free = "", placeholder = tr("Search"), isBig = false }) {
    opened?.hidePopover();
    let at = 0;
    let shown = [];
    const found = h("div", { class: "found", role: "listbox", id: "flyout-found", "aria-multiselectable": isMulti ? "true" : null });
    const find = h("input", { type: "search", placeholder, "aria-label": placeholder, role: "combobox", "aria-expanded": "true", "aria-controls": "flyout-found", autocomplete: "off", oninput: () => { at = 0; draw(); } });
    const box = h("div", { class: "flyout" + (isBig ? " big" : ""), popover: "auto" }, h("div", { class: "find" }, find), found);

    function pick(entry) {
        if (!entry) return;
        if (!isMulti) box.hidePopover();
        choose(entry.id, entry);
        if (isMulti) draw();
    }

    function draw() {
        const query = find.value.trim();
        const on = chosen();
        const hits = entries.filter(entry => !query || matches(query, entry.name, entry.id, entry.help, entry.words, entry.group));
        // The name first: "sword" means a sword, not everything that mentions one.
        if (query) hits.sort((a, b) => matches(query, b.name) - matches(query, a.name));
        shown = hits.slice(0, LIMIT);
        if (free && query && !entries.some(entry => entry.id.toLowerCase() === query.toLowerCase())) shown.push({ id: query, name: tr`${free} '${query}'` });
        at = Math.min(at, shown.length - 1);
        let group = "";
        fill(found, shown.map((entry, index) => {
            const head = !query && entry.group && entry.group !== group && h("div", { class: "group" }, entry.group);
            group = entry.group ?? group;
            return [head, h("div", { id: "flyout-" + index, class: "option-row" + (on.has(entry.id) ? " on" : ""), role: "option", "aria-selected": String(index === at), onclick: () => { at = index; pick(entry); }, onmousemove: () => { if (at !== index) { at = index; mark(); } } },
                h("span", { class: "title" }, entry.name || entry.id), h("span", { class: "side" }, entry.side ?? (entry.name && !entry.name.includes(entry.id) && !entry.help ? entry.id : "")),
                entry.help && h("span", { class: "help" }, entry.help))];
        }), shown.length === 0 && h("div", { class: "none" }, tr("Nothing matches.")), hits.length > LIMIT && h("div", { class: "none" }, tr`${hits.length - LIMIT} more. Start typing to narrow it down.`));
        mark();
    }

    function mark(isMoved = false) {
        [...found.querySelectorAll(".option-row")].forEach((row, index) => row.setAttribute("aria-selected", String(index === at)));
        find.setAttribute("aria-activedescendant", "flyout-" + at);
        if (isMoved) found.querySelector("#flyout-" + at)?.scrollIntoView({ block: "nearest" });
    }

    find.addEventListener("keydown", event => {
        const step = { ArrowDown: 1, ArrowUp: -1 }[event.key];
        if (step && shown.length > 0) {
            at = (at + step + shown.length) % shown.length;
            mark(true);
        } else if (event.key === "Enter") {
            pick(shown[at]);
        } else {
            return;
        }
        event.preventDefault();
        event.stopPropagation();
    });
    box.addEventListener("toggle", event => {
        if (event.newState !== "closed") return;
        if (opened === box) opened = null;
        box.remove();
        if (anchor.isConnected && (document.activeElement === document.body || box.contains(document.activeElement))) anchor.focus();
    });
    // Inside a dialog the list has to be its child, or the dialog would block the clicks.
    (anchor.closest("dialog") ?? document.body).append(box);
    opened = box;
    draw();
    box.showPopover();
    place(box, anchor);
    find.focus();
}
