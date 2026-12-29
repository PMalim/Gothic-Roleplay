// The panel on the right: everything about the chosen area.
import { field, fill, h, options } from "../dom.js";
import { bind } from "../form/binding.js";
import { numberInput, textInput } from "../form/controls.js";
import { entityInput } from "../form/entity.js";
import { nameIn } from "../npc/catalog.js";
import { icon } from "../ui/icons.js";
import { cropsSection } from "./crops.js";
import { jobsSection } from "./jobs.js";
import { crosses, sizeOf } from "./shape.js";
import { visitsSection } from "./visits.js";

/** Areas this one can lie in: not itself and nothing that lies in it. */
export function parentsFor(book, id) {
    const inside = new Set([id]);
    for (let before = -1; before !== inside.size;) {
        before = inside.size;
        for (const area of book.areas) if (inside.has(area.json.inside)) inside.add(area.id);
    }
    return [["", tr("— (a border of its own)")], ...book.areas.filter(area => !inside.has(area.id)).map(area => [area.id, area.json.name])];
}

const size = shape => {
    const metres = sizeOf(shape);
    return metres >= 10000 ? tr`${(metres / 10000).toFixed(1)} ha` : tr`${Math.round(metres)} m²`;
};

function borderSection(tools) {
    const { draft, book } = tools;
    const { json, entry } = draft.area;
    const facts = h("p", { class: "muted" });
    const drawFacts = () => {
        facts.className = crosses(json.shape) ? "error" : "muted";
        facts.textContent = crosses(json.shape) ? tr("The outline crosses itself.") : tr`${json.shape.length} points, ${size(json.shape)}`;
    };
    tools.onShape(drawFacts);
    drawFacts();
    const inside = h("select", { onchange: () => {
        if (inside.value) {
            json.inside = inside.value;
            delete json.community;
        } else {
            json.community = book.communityOf(json) || undefined;
            delete json.inside;
        }
        tools.changed();
        tools.redraw();
    } }, options(parentsFor(book, entry.id), json.inside ?? ""));
    const owner = book.communityOf(json);
    return h("section", { class: "block" },
        h("header", {}, h("h3", {}, tr("Border")), h("span", { class: "space" }), h("button", { type: "button", class: "small", onclick: tools.drawAgain }, tr("Draw anew"))),
        facts,
        h("div", { class: "hint" }, tr("Drag a point to move it. Drag a small dot between points to add one. The right mouse button removes a point.")),
        h("div", { class: "fields" },
            field(tr("Name"), textInput(bind(json, "name", tools.changed))),
            field(tr("Lies in"), inside),
            json.inside
                ? h("p", { class: "muted" }, tr`Whose land: ${nameIn("communities", owner) || tr("nobody's")}`)
                : h("div", { class: "field" }, h("span", { class: "label" }, tr("Whose land")), entityInput(bind(json, "community", tools.changed), "communities", { empty: tr("nobody's") }), h("span", { class: "hint" }, tr("Players see its name and their relation when they enter."))),
            field(tr("Height of the ground"), numberInput(bind(json, "ground", tools.changed)), tr("Measured while drawing. Plants and beasts appear near this height, not on roofs or in caves."))));
}

export function areaForm(host, tools) {
    const { draft } = tools;
    const { entry, json } = draft.area;
    const scroll = host.scrollTop;
    fill(host, h("div", { class: "area-form" },
        h("div", { class: "row" }, h("h2", { class: "grow" }, json.name || entry.id), h("button", { type: "button", class: "quiet icon-only", title: tr("Show on the map"), "aria-label": tr("Show on the map"), onclick: tools.show }, icon("pin")),
            h("button", { type: "button", class: "danger icon-only", title: tr("Remove"), "aria-label": tr("Remove the area"), onclick: tools.remove }, icon("trash"))),
        h("code", { class: "muted" }, entry.id),
        borderSection(tools), cropsSection(tools), jobsSection(tools), visitsSection(tools), tools.savebar));
    host.scrollTop = scroll;
}
