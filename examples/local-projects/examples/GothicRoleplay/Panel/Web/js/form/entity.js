// Choosing a thing of the world by name: an item, a character, a mission, a guild. The file keeps its id.
import { fill, h } from "../dom.js";
import { entriesOf, idBeside, isOpen, nameIn } from "../npc/catalog.js";
import { openFlyout } from "../ui/flyout.js";
import { icon } from "../ui/icons.js";

const freeText = source => isOpen(source) ? tr("Use") : "";

/** One thing. isRequired: it cannot be saved without it. taken(): ids missing from the list. picked(): after the choice. */
export function entityInput(value, source, { empty = tr("Choose..."), isRequired = false, taken = () => [], picked = () => {} } = {}) {
    const title = h("span", { class: "title" });
    const id = h("span", { class: "id" });
    const button = h("button", { type: "button", class: "combo", "aria-haspopup": "listbox", onclick: () => {
        const clear = value.get() && !isRequired ? [{ id: "", name: tr("Clear"), side: "" }] : [];
        openFlyout(button, [...clear, ...entriesOf(source).filter(entry => !taken().includes(entry.id))], { free: freeText(source), chosen: () => new Set([value.get()]), choose: chosen => { value.set(chosen === "" ? undefined : chosen); draw(); picked(); } });
    } }, title, id, icon("down"));

    function draw() {
        const current = value.get();
        const name = current && nameIn(source, current);
        title.textContent = name || current || empty;
        title.title = name || "";
        title.classList.toggle("muted", !current);
        button.toggleAttribute("data-missing", isRequired && !current);
        id.textContent = current ? idBeside(name, current) : "";
    }

    draw();
    return button;
}

/** Several things as chips. A single one is saved as a text, unless the field always wants lists. */
export function entityChips(value, source, { isAlwaysList = false, add = tr("Add") } = {}) {
    const host = h("div", { class: "chips" });
    const names = [value.get() ?? []].flat().filter(Boolean);
    const store = () => value.set(names.length === 0 ? (isAlwaysList ? undefined : []) : names.length === 1 && !isAlwaysList ? names[0] : [...names]);
    const more = h("button", { type: "button", class: "small", "aria-haspopup": "listbox", onclick: () => openFlyout(more, entriesOf(source), {
        isMulti: true, free: freeText(source), chosen: () => new Set(names),
        choose: id => {
            const at = names.indexOf(id);
            if (at < 0) names.push(id);
            else names.splice(at, 1);
            store();
            draw();
        },
    }) }, icon("add"), add);

    function draw() {
        for (const chip of host.querySelectorAll(".chip")) chip.remove();
        host.prepend(...names.map(id => h("span", { class: "chip", title: id }, h("span", {}, nameIn(source, id) || id),
            h("button", { type: "button", class: "quiet icon-only", "aria-label": tr`Remove ${nameIn(source, id) || id}`, onclick: () => { names.splice(names.indexOf(id), 1); store(); draw(); } }, icon("close")))));
    }

    host.append(more);
    draw();
    return host;
}

/** Thing → value: how many pieces, what range, what attitude. item(binding) builds the field of the value. */
export function entityPairs(value, source, { item, first = 1, add = tr("Add"), isText = false } = {}) {
    const host = h("div", { class: "rows" });
    const current = value.get();
    const pairs = typeof current === "object" && current !== null && !Array.isArray(current)
        ? Object.entries(current)
        : [current ?? []].flat().map(name => [name, first]);
    const store = () => value.set(pairs.length === 0 ? undefined : Object.fromEntries(pairs));
    const more = h("button", { type: "button", class: "small", "aria-haspopup": "listbox", onclick: () => openFlyout(more, entriesOf(source).filter(entry => !pairs.some(([id]) => id === entry.id)), {
        free: freeText(source),
        choose: id => {
            if (pairs.some(pair => pair[0] === id)) return;
            pairs.push([id, structuredClone(first)]);
            store();
            draw();
            [...host.querySelectorAll(".pair")].at(-1).querySelector("input, select, textarea")?.focus();
        },
    }) }, icon("add"), add);

    function draw() {
        fill(host, pairs.map((pair, index) => {
            const name = nameIn(source, pair[0]) || pair[0];
            const field = item({ get: () => pair[1], set: next => { if (next !== undefined) { pair[1] = next; store(); } } });
            field.setAttribute("aria-label", name);
            return h("div", { class: "pair" + (isText ? " text" : "") }, h("span", { class: "title", title: pair[0] }, name), field,
                h("button", { type: "button", class: "quiet icon-only", "aria-label": tr`Remove ${name}`, onclick: () => { pairs.splice(index, 1); store(); draw(); } }, icon("close")));
        }), h("div", {}, more));
    }

    draw();
    return host;
}
