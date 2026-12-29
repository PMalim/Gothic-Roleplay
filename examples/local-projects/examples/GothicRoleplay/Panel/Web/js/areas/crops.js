// "What grows here": crops of the area, their points on the map, and work with a hoe.
import { attempt, h } from "../dom.js";
import { objectForm, typed } from "../form/schema.js";
import { gameName, technical } from "../npc/catalog.js";
import { icon } from "../ui/icons.js";
import { onGround } from "./book.js";
import { scatter } from "./shape.js";

const MOST = 200;
const HOE = "ITMI_RAKE";

/** A switch with a text; change(isOn) is called after a click. */
export function toggle(text, isOn, change, hint) {
    const input = h("input", { type: "checkbox", role: "switch", checked: isOn, onchange: () => change(input.checked) });
    return h("div", {}, h("label", { class: "switch" }, input, h("span", {}, text)), hint && h("div", { class: "hint" }, hint));
}

/** The state of a saved field in the game, or null. */
function nowOf(crop, catalog) {
    const state = catalog.fieldStates[crop.entry.id];
    if (!state || crop.entry.version === "") return null;
    const soil = state.soil === null || state.soil === undefined ? "" : tr`, soil ${state.soil} of 100`;
    const stands = (crop.json.workers ?? []).length > 0 && state.workers.every(worker => worker.isDead);
    return h("p", { class: stands ? "error" : "muted" }, tr`Grown ${state.grown} of ${(crop.json.points ?? []).length}`, soil, stands && tr(". Nobody on the list works here, so nothing grows back."));
}

/** tools: { draft, book, catalog, changed(), redraw(), put(tool or null), isPutting(crop) }. */
export function cropsSection(tools) {
    const { draft, catalog, book } = tools;
    const add = () => {
        book.newCrop(draft, { item: "ITPL_BEET", area: draft.area.entry.id, respawnSeconds: 600, points: [] });
        tools.changed();
        tools.redraw();
        sow(draft.crops.at(-1), 20, tools);
    };
    return h("section", { class: "block" },
        h("header", {}, h("h3", {}, tr("What grows here"))),
        h("div", { class: "hint" }, tr("Things players gather and the soil they can hoe.")),
        draft.crops.map(crop => cropCard(crop, tools)),
        h("div", {}, h("button", { type: "button", class: "small", onclick: add }, icon("add"), tr("Add a crop"))));
}

/** Spreads the crop over the area anew. */
async function sow(crop, count, tools) {
    const { json } = tools.draft.area;
    const points = await attempt(() => onGround(scatter(json.shape, Math.min(MOST, count)), json.ground ?? 0));
    if (!points) return;
    if (points.length === 0) {
        await attempt(() => Promise.reject(new Error(tr("There is no ground at this height here. Correct the height of the ground in 'Border'."))));
        return;
    }
    crop.json.points = [...points];
    tools.changed();
    tools.redraw();
}

function putter(crop, tools) {
    const ground = () => tools.draft.area.json.ground ?? 0;
    const settle = async (index, x, z) => {
        const found = await attempt(() => onGround([[x, z]], ground()));
        if (!found) return;
        if (found.length === 1) crop.json.points.splice(index, index < crop.json.points.length ? 1 : 0, found[0]);
        else await attempt(() => Promise.reject(new Error(tr("There is nothing to stand on here."))));
        tools.changed();
        tools.redraw();
    };
    crop.json.points ??= [];
    return {
        kind: "put",
        owner: crop,
        points: () => crop.json.points,
        add: (x, z) => settle(crop.json.points.length, x, z),
        move: settle,
        remove: index => { crop.json.points.splice(index, 1); tools.changed(); tools.redraw(); },
    };
}

function cropCard(crop, tools) {
    const { draft, catalog, book } = tools;
    const { json } = crop;
    const context = { catalog, changed: tools.changed };
    const count = h("input", { type: "number", min: 1, max: MOST, value: (json.points ?? []).length || 20, "aria-label": tr("How many") });
    const isPutting = tools.isPutting(crop);
    const owner = book.communityOf(draft.area.json);
    const work = json.work && h("div", { class: "block" }, objectForm(typed("FieldWork"), json.work, context, { shown: ["title", "tool", "stamina", "pay"] }));
    return h("div", { class: "block" },
        h("header", {}, h("h3", {}, technical(json.item, gameName("items", json.item))), h("span", { class: "space" }),
            h("button", { type: "button", class: "quiet icon-only small", title: tr("Remove"), "aria-label": tr("Remove the crop"), onclick: () => {
                draft.crops.splice(draft.crops.indexOf(crop), 1);
                if (crop.entry.version !== "") draft.removed.push(crop);
                tools.put(null);
                tools.changed();
                tools.redraw();
            } }, icon("trash"))),
        nowOf(crop, catalog),
        objectForm(typed("ItemField"), json, context, { only: ["item", "respawnSeconds", "workers"] }),
        h("div", { class: "field" }, h("span", { class: "label" }, tr`Plants: ${(json.points ?? []).length}`),
            h("div", { class: "row" }, count,
                h("button", { type: "button", onclick: () => sow(crop, Number(count.value) || 1, tools) }, tr("Spread anew")),
                h("button", { type: "button", "aria-pressed": String(isPutting), class: isPutting ? "primary" : "", onclick: () => { tools.put(isPutting ? null : putter(crop, tools)); tools.redraw(); } }, icon("pin"), isPutting ? tr("Finish (Esc)") : tr("Place by hand"))),
            h("span", { class: "hint" }, isPutting ? tr("Click the ground to add a plant, click a plant to remove it, drag to move it.") : tr("Spreads that many plants evenly inside the outline."))),
        toggle(tr("Players can hoe the soil"), !!json.work, isOn => {
            if (isOn) json.work = { title: draft.area.json.name, tool: HOE, ...owner ? { pay: { community: owner, gold: 1, experience: 2 } } : {} };
            else delete json.work;
            tools.changed();
            tools.redraw();
        }, tr("With the tool in hand, anywhere in this area, for stamina. On better soil everything grows faster.")),
        work,
        owner && toggle(tr("Gathering here is theft"), !!json.owner, isOn => {
            if (isOn) json.owner = owner;
            else delete json.owner;
            tools.changed();
        }, tr("Except for friends and those who have a mission from the owners.")));
}
