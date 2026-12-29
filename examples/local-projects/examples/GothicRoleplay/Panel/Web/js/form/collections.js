// Lists and sets of named things: unfolding cards, order, places on the map.
import { fill, h } from "../dom.js";
import { pickPlace } from "../map/pick.js";
import { entriesOf, isOpen, nameIn } from "../npc/catalog.js";
import { openFlyout } from "../ui/flyout.js";
import { icon } from "../ui/icons.js";
import { bind } from "./binding.js";
import { rulesText } from "./ruleText.js";
import { objectForm, valueControl } from "./schema.js";

const button = (name, label, onclick, disabled = false) => h("button", { type: "button", class: "quiet icon-only small", "aria-label": label, title: label, disabled, onclick: event => { event.preventDefault(); onclick(); } }, icon(name));

/** What a thing on the list is about, before it is unfolded. */
function summaryOf(item, context) {
    const text = [item.ask, item.title, item.lines?.[0], item.label, item.item && nameIn("items", item.item), item.target && nameIn("targets", item.target), item.tree, item.ani].find(Boolean) ?? tr("New entry");
    const who = [
        ...(item.npcs ?? []).map(id => nameIn("npcs", id) || id), ...(item.communities ?? []).map(id => nameIn("communities", id) || id),
        ...(item.attitudes ?? []).map(id => nameIn("attitudes", id) || id),
        ...(item.missions ?? []).map(id => nameIn("missions", id) || id),
        typeof item.when === "object" && rulesText(item.when, "when", context.catalog),
    ].filter(Boolean);
    return [text, who.length > 0 && h("span", { class: "muted" }, "  " + who.join(", "))];
}

/** A list of objects. openFirst: new entries open at once, the rest are folded. */
export function arrayForm(schema, value, context, { add = tr("Add") } = {}) {
    const host = h("div", { class: "rows" });
    const items = value.get() ?? [];
    const opened = new Set(items.length === 1 ? items : []);
    const store = () => value.set(items.length > 0 ? items : undefined);

    function move(index, to) {
        const [item] = items.splice(index, 1);
        if (to !== null) items.splice(to, 0, item);
        store();
        draw();
    }

    function card(item, index) {
        const what = h("span", { class: "what" }, summaryOf(item, context));
        const inside = h("div", { class: "inside" });
        const changed = () => { store(); fill(what, summaryOf(item, context)); };
        const build = () => { if (inside.childElementCount === 0) inside.append(objectForm(schema, item, { ...context, changed }, { showsAll: true })); };
        const box = h("details", { class: "block", open: opened.has(item), ontoggle: () => { if (box.open) { opened.add(item); build(); } else opened.delete(item); } },
            h("summary", {}, icon("chevron"), what,
                button("upper", tr("Higher"), () => move(index, index - 1), index === 0), button("lower", tr("Lower"), () => move(index, index + 1), index === items.length - 1),
                button("trash", tr("Remove"), () => move(index, null))),
            inside);
        if (box.open) build();
        return box;
    }

    const draw = () => fill(host, items.map(card), h("div", {}, h("button", { type: "button", class: "small", onclick: () => {
        const item = {};
        items.push(item);
        opened.add(item);
        store();
        draw();
    } }, icon("add"), add)));
    draw();
    return host;
}

/** Name → object, e.g. a merchant → their goods. */
export function mapForm(schema, value, source, context) {
    const host = h("div", { class: "rows" });
    const target = value.get() ?? {};
    const store = () => value.set(Object.keys(target).length > 0 ? target : undefined);
    const add = h("button", { type: "button", class: "small", "aria-haspopup": "listbox", onclick: () => openFlyout(add, entriesOf(source).filter(entry => !(entry.id in target)), {
        free: isOpen(source) ? tr("Use") : "", choose: id => { target[id] ??= {}; store(); draw(id); },
    }) }, icon("add"), tr("Add"));
    const draw = (opened = "") => fill(host, Object.keys(target).map(id => {
        const name = nameIn(source, id) || id;
        return h("details", { class: "block", open: id === opened },
            h("summary", {}, icon("chevron"), h("span", { class: "what" }, name, name !== id && h("span", { class: "muted" }, "  " + id)), button("trash", tr`Remove ${name}`, () => { delete target[id]; store(); draw(); })),
            h("div", { class: "inside" }, valueControl(schema, bind(target, id, store), "*", context)));
    }), h("div", {}, add));
    draw();
    return host;
}

/** A list of places [x, y, z], e.g. where herbs grow. */
export function pointsInput(value) {
    const host = h("div", { class: "rows" });
    const points = value.get() ?? [];
    const store = () => value.set([...points]);
    const pick = async index => {
        const [x, y, z] = points[index] ?? points.at(-1) ?? [];
        const place = await pickPlace(tr("Point at a place"), x === undefined ? null : { x, y, z });
        if (!place) return;
        points[index] = [place.x, place.y, place.z];
        store();
        draw();
    };
    const draw = () => fill(host,
        points.map((point, index) => h("div", { class: "row" }, h("span", { class: "mono grow" }, point.join(", ")),
            button("pin", tr("Change on the map"), () => pick(index)), button("trash", tr("Remove the place"), () => { points.splice(index, 1); store(); draw(); }))),
        h("div", {}, h("button", { type: "button", class: "small", onclick: () => pick(points.length) }, icon("pin"), tr("Add from the map"))));
    draw();
    return host;
}
