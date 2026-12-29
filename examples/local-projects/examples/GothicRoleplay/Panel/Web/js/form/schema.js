// A form made from the schema of the game: a new field of a server class shows here by itself.
import { fill, h } from "../dom.js";
import { openFlyout } from "../ui/flyout.js";
import { icon } from "../ui/icons.js";
import { bind } from "./binding.js";
import { arrayForm, mapForm, pointsInput } from "./collections.js";
import { checkbox, choice, jsonInput, linesInput, namesInput, numberInput, numbersInput, textInput } from "./controls.js";
import { effectsEditor } from "./effects.js";
import { entityChips, entityInput, entityPairs } from "./entity.js";
import { enums, isLong, labelOf, sourceOf } from "./labels.js";
import { repeatInput } from "./repeat.js";
import { rulesEditor } from "./rules.js";
import { hoursInput, pointInput } from "./ruleValues.js";

const refOf = schema => schema.$ref?.replace("#/$defs/", "");
export const typed = name => ({ $ref: "#/$defs/" + name });
export const resolve = (schema, context) => schema.$ref ? context.catalog.schema.$defs[refOf(schema)] : schema;
const isScalar = shape => ["string", "boolean", "integer", "number"].includes(shape.type) || !!shape.enum;

function isWide(schema, name, context) {
    const shape = resolve(schema, context);
    return isLong(name) || ["when", "do"].includes(refOf(schema)) || !isScalar(shape) || sourceOf(context.type, name) === "animations";
}

/**
 * Fields of an object. only: just these, in this order, always seen. Without only the filled ones and those given in shown
 * are seen,
 * and the rest is added from a list. showsAll: all are seen.
 */
export function objectForm(schema, target, context, { only = null, shown = [], hidden = [], showsAll = false, hiddenLabel = null } = {}) {
    const host = h("div", { class: "fields" });
    const type = refOf(schema) ?? "NpcDefinition";
    const all = resolve(schema, context).properties;
    const names = only ?? Object.keys(all).filter(name => name !== "$schema" && !hidden.includes(name));
    const always = new Set(only || showsAll ? names : shown);
    const visible = new Set([...always, ...Object.keys(target)]);
    const more = h("button", { type: "button", class: "small", "aria-haspopup": "listbox", onclick: () => openFlyout(more,
        names.filter(name => !visible.has(name)).map(name => ({ id: name, name: labelOf(type, name)[0], help: labelOf(type, name)[1] })),
        { choose: name => { visible.add(name); draw(); } }) }, icon("add"), tr("Add a field"));

    function draw() {
        fill(host, names.filter(name => visible.has(name)).map(name => fieldOf(name)),
            names.some(name => !visible.has(name)) && h("div", { class: "field wide" }, h("div", {}, more)));
    }

    function fieldOf(name) {
        const [label, hint] = labelOf(type, name);
        const control = valueControl(all[name], bind(target, name, context.changed), name, { ...context, type });
        const isSimple = control.matches("input, select, textarea");
        if (!isSimple) control.setAttribute("aria-label", control.matches("button") ? `${label}: ${control.textContent}` : label);
        if (!isSimple && !control.matches("button, label")) control.setAttribute("role", "group");
        return h(isSimple ? "label" : "div", { class: "field" + (isWide(all[name], name, { ...context, type }) ? " wide" : "") },
            h("span", { class: "label", hidden: label === hiddenLabel ? "" : null }, label,
                !always.has(name) && h("button", { type: "button", class: "quiet icon-only small", "aria-label": tr`Remove the field ${label}`, onclick: () => { visible.delete(name); delete target[name]; context.changed(); draw(); } }, icon("close"))),
            control, hint && h("span", { class: "hint" }, hint));
    }

    draw();
    return host;
}

const enumEntries = shape => shape.enum.map(id => [id, enums[id] ?? id]);

/** One field for any shape from the schema. */
export function valueControl(schema, value, name, context) {
    const reference = refOf(schema);
    if (reference === "when" || reference === "do") return rulesEditor(value, reference, context);
    if (reference === "PointDef") return pointInput(value);

    const shape = resolve(schema, context);
    const source = sourceOf(context.type, name);
    if (name === "points") return pointsInput(value);
    if (context.type === "BeastVisit" && name === "hours") return hoursInput(value);
    if (name === "scheme") return choice(value, context.catalog.mobs.schemes.map(scheme => [scheme.id, scheme.name]), { hasEmpty: true, empty: tr("Its own") });
    if (reference === "RepeatRule") return repeatInput(value, { isMission: context.type === "MissionDefinition" });
    if (shape.enum) return choice(value, enumEntries(shape), { hasEmpty: true, empty: shape.default ? enums[shape.default] ?? shape.default : "—" });
    if (shape.anyOf) return linesInput(value);
    const placeholder = shape.default === undefined ? undefined : String(shape.default);
    switch (shape.type) {
        case "string": return source ? entityInput(value, source, { empty: placeholder ?? tr("Choose...") }) : textInput(value, { isLong: isLong(name), placeholder });
        case "boolean": return checkbox(value, "", shape.default === true);
        case "integer": return numberInput(value, { isWhole: true, placeholder });
        case "number": return numberInput(value, { placeholder });
        case "array": return listControl(shape.items, value, name, source, context);
        case "object": return shape.additionalProperties ? mapControl(shape, value, name, source, context) : nestedForm(schema, value, context);
        default: return jsonInput(value);
    }
}

function listControl(items, value, name, source, context) {
    const shape = resolve(items, context);
    if (refOf(items) === "ItemEffect") return effectsEditor(value, context);
    if (name === "lines") return linesInput(value, { isAlwaysList: true });
    if (shape.type === "string" || shape.enum) return source ? entityChips(value, source, { isAlwaysList: true }) : namesInput(value);
    if (shape.type === "integer" || shape.type === "number") return numbersInput(value);
    return shape.type === "object" ? arrayForm(items, value, context) : jsonInput(value);
}

function mapControl(map, value, name, source, context) {
    const shape = resolve(map.additionalProperties, context);
    // For example parameters: a thing of its own under every name.
    if (shape.type === "object") return mapForm(map.additionalProperties, value, source, { ...context, type: name });
    const item = binding => valueControl(map.additionalProperties, binding, "*", context);
    const first = shape.type === "string" ? "" : shape.enum ? shape.enum[0] : shape.type === "array" ? [1, 1] : 1;
    return entityPairs(value, source ?? "none", { item, first, isText: shape.type === "string" });
}

function nestedForm(schema, value, context) {
    const target = value.get() ?? {};
    // An untouched empty object stays out of the file.
    return h("div", { class: "block" }, objectForm(schema, target, { ...context, changed: () => value.set(Object.keys(target).length > 0 ? target : undefined) }, { showsAll: true }));
}

/** A large form split into cards: [{ title, hint, fields }]. */
export function groupedForm(schema, target, context, groups) {
    return h("div", { class: "form" }, groups.map(group => h("section", { class: "block" },
        h("header", {}, h("h3", {}, group.title)), group.hint && h("div", { class: "hint" }, group.hint),
        objectForm(schema, target, context, { only: group.fields, hiddenLabel: group.title }))));
}
