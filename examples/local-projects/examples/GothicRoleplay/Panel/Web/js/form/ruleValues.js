// The field of the value of one requirement or action, chosen by its shape.
import { fill, h } from "../dom.js";
import { pickPlace } from "../map/pick.js";
import { icon } from "../ui/icons.js";
import { bind } from "./binding.js";
import { jsonInput, numberInput, rangeInput, segments, textInput } from "./controls.js";
import { effectsEditor } from "./effects.js";
import { entityChips, entityInput } from "./entity.js";
import { splits } from "./ruleSides.js";
import { rulesEditor } from "./rules.js";
import { amountInput, thingLine } from "./thingLine.js";

const starts = { Flag: true, Number: 1, Fraction: 0.5, Text: "", Names: [], Range: 1, Hours: ["08:00", "20:00"], Cooldown: { fact: "", minutes: 60 }, Point: {}, Effects: [], Requirement: {}, Requirements: [{}] };

export function startOf(kind) {
    if (splits(kind)) return {};
    if (kind.shape === "Ranges" || kind.shape === "Amounts") return 1;
    return structuredClone(starts[kind.shape] ?? JSON.parse(kind.example));
}

const addWords = { items: tr("Item"), missions: tr("Mission"), npcs: tr("Character"), facts: tr("Fact"), communities: tr("Group"), guilds: tr("Guild"), stats: tr("Attribute"), recipes: tr("Recipe"), bonuses: tr("Bonus"), dialogues: tr("Dialogue") };

/** Rzecz i ile jej, w pliku { id: ile }. */
function pairLine(kind, value, field, taken) {
    let [id, amount = 1] = Object.entries(value.get() ?? {})[0] ?? [];
    const store = () => value.set(id === undefined ? {} : { [id]: amount });
    return thingLine({ get: () => id, set: next => { id = next; store(); } }, kind.source, { taken }, field({ get: () => amount, set: next => { amount = next; store(); } }));
}

/** taken(): things chosen in the other rows of the same type. */
export function ruleValue(kind, value, role, context, taken) {
    const add = addWords[kind?.source] ?? tr("Add");
    if (kind && splits(kind)) return pairLine(kind, value, kind.shape === "Ranges" ? rangeInput : amount => amountInput(amount, { unit: kind.shape === "Items" ? "szt." : "" }), taken);
    switch (kind?.shape) {
        case "Flag": return role === "do" ? h("div", { class: "plain" }, tr("No further settings.")) : segments(value, [[true, tr("Yes")], [false, tr("No")]]);
        case "Number": return numberInput(value, { isWhole: true });
        case "Fraction": return numberInput(value);
        case "Text": return kind.source ? entityInput(value, kind.source) : textInput(value);
        case "Names": return entityChips(value, kind.source, { add });
        case "Range": case "Ranges": return rangeInput(value);
        case "Amounts": return numberInput(value, { isWhole: true });
        case "Hours": return hoursInput(value);
        case "Cooldown": return cooldownInput(value);
        case "Point": return pointInput(value);
        case "Effects": return effectsEditor(value, context);
        case "Requirement": return rulesEditor(value, "when", context);
        case "Requirements": return alternatives(value, context);
        default: return jsonInput(value, kind?.example);
    }
}

export function hoursInput(value) {
    const hours = [...(value.get() ?? [])];
    const side = index => {
        const input = h("input", { type: "time", value: hours[index] === "24:00" ? "00:00" : hours[index], "aria-label": index === 0 ? tr("from") : tr("to"), onchange: () => {
            if (input.value === "") return;
            hours[index] = input.value;
            value.set([...hours]);
        } });
        return input;
    };
    return h("div", { class: "numbers" }, tr("from"), side(0), tr("to"), side(1));
}

function cooldownInput(value) {
    const content = { ...value.get() };
    const store = () => value.set({ ...content });
    return h("div", { class: "rows" }, entityInput(bind(content, "fact", store), "facts", { empty: tr("Counted from what?") }), h("div", { class: "numbers" }, numberInput(bind(content, "minutes", store), { label: tr("minutes") }), tr("minutes")));
}

export function pointInput(value) {
    const host = h("div", { class: "numbers" });
    const point = { ...value.get() };
    const store = () => value.set({ ...point });
    const draw = () => fill(host, [["x", "x"], ["y", tr("height")], ["z", "z"], ["angle", tr("direction")]].map(([key, label]) => numberInput(bind(point, key, store), { placeholder: label, label })),
        h("button", { type: "button", onclick: async () => {
            const place = await pickPlace(tr("Point at a place"), point.x === undefined ? null : point);
            if (!place) return;
            Object.assign(point, place);
            store();
            draw();
        } }, icon("pin"), tr("From the map")));
    draw();
    return host;
}

function alternatives(value, context) {
    const host = h("div", { class: "rows" });
    const sets = [...(value.get() ?? [])];
    const store = () => value.set([...sets]);
    const draw = () => fill(host,
        sets.map((_, index) => h("div", { class: "block" },
            h("header", {}, h("h3", {}, tr`Variant ${index + 1}`), h("span", { class: "space" }),
                h("button", { type: "button", class: "quiet icon-only small", "aria-label": tr`Remove variant ${index + 1}`, onclick: () => { sets.splice(index, 1); store(); draw(); } }, icon("trash"))),
            rulesEditor({ get: () => sets[index], set: next => { sets[index] = next ?? {}; store(); } }, "when", context))),
        h("div", {}, h("button", { type: "button", class: "small", onclick: () => { sets.push({}); store(); draw(); } }, icon("add"), tr("Add a variant"))));
    draw();
    return host;
}
