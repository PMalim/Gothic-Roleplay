// A list of rows "type + value": requirements, actions, goals and rewards of missions look and work the same.
import { fill, h } from "../dom.js";
import { openFlyout } from "../ui/flyout.js";
import { icon } from "../ui/icons.js";

/**
 * rows: [{ key, content }], the list changes it in place and calls store().
 * types: [{ key, title, help, group, words, isMany }]. isMany: the type can appear in several rows.
 * isOrdered: the order matters, so rows can be moved.
 * valueOf(type, row) builds the field of the value, startOf(type) gives the value of a new row, isAlike(old, next, row) lets
 * it stay when the type changes.
 */
export function typedRows({ rows, types, store, valueOf, startOf, isAlike = () => false, add: addText, placeholder, empty = "", quick = [], isOrdered = false }) {
    const host = h("div", { class: "rows" });
    const typeOf = key => types.find(type => type.key.toLowerCase() === key.toLowerCase());
    const isUsed = type => rows.some(row => row.key.toLowerCase() === type.key.toLowerCase());
    const add = h("button", { type: "button", class: "small", "aria-haspopup": "listbox", onclick: () => pick(add, "", append) }, icon("add"), addText);

    function append(type) {
        rows.push({ key: type.key, content: startOf(type) });
        store();
        draw();
        enter(rows.length - 1);
    }

    /** A new row asks at once what it is about: opens the list of things or puts the cursor in the field. */
    function enter(index) {
        const value = host.children[index].querySelector(".value");
        const missing = value.querySelector("button[data-missing]");
        if (missing) missing.click();
        else value.querySelector("input, select, textarea, button")?.focus();
    }

    function pick(anchor, current, choose) {
        const free = types.filter(type => type.isMany || type.key === current || !isUsed(type));
        openFlyout(anchor, free.map(type => ({ id: type.key, name: type.title, help: type.help, group: type.group, words: type.words })), {
            isBig: true, placeholder,
            chosen: () => new Set([current]),
            choose: key => { if (key !== current) choose(typeOf(key)); },
        });
    }

    function change(row, type) {
        const old = typeOf(row.key);
        Object.assign(row, { key: type.key, content: old && isAlike(old, type, row) ? row.content : startOf(type) });
        store();
        draw();
        enter(rows.indexOf(row));
    }

    function rowForm(row, index) {
        const type = typeOf(row.key);
        const title = type?.title ?? row.key;
        const select = h("button", { type: "button", class: "combo", "aria-haspopup": "listbox", "aria-label": tr`Type: ${title}`, onclick: () => pick(select, row.key, next => change(row, next)) },
            h("span", { class: "title", title }, title), icon("down"));
        return h("div", { class: "rule", role: "group", "aria-label": title },
            h("div", { class: "what" }, select, type?.help && h("div", { class: "hint" }, type.help)),
            h("div", { class: "value" }, valueOf(type, row)),
            h("div", { class: "tools" },
                isOrdered && index > 0 && h("button", { type: "button", class: "quiet icon-only", "aria-label": tr`Higher: ${title}`, onclick: () => raise(index) }, icon("upper")),
                h("button", { type: "button", class: "quiet icon-only", "aria-label": tr`Remove: ${title}`, onclick: () => { rows.splice(index, 1); store(); draw(); add.focus(); } }, icon("close"))));
    }

    function raise(index) {
        rows.splice(index - 1, 0, ...rows.splice(index, 1));
        store();
        draw();
        host.children[index - 1].querySelector(".what button").focus();
    }

    const draw = () => fill(host, rows.map(rowForm), rows.length === 0 && empty && h("p", { class: "muted", style: { margin: 0 } }, empty),
        h("div", { class: "chips" }, add, quick.map(typeOf).filter(type => type && !isUsed(type))
            .map(type => h("button", { type: "button", class: "small quiet", onclick: () => append(type) }, type.title))));
    draw();
    return host;
}

/** A row that cannot be saved yet: no thing was chosen or a number is missing. */
export function unfinishedIn(form) {
    const field = form.querySelector(".rule [data-missing], .rule :is(input, textarea):invalid");
    for (let box = field?.closest("details"); box; box = box.parentElement.closest("details")) box.open = true;
    return field;
}
