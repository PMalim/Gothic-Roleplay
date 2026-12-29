// Parameters of a tree, e.g. lines. An attached block shows its values, and a character can have its own only where it
// wants.
import { fill, h } from "../dom.js";
import { jsonInput, linesInput, numberInput, textInput } from "../form/controls.js";
import { isLines, parameterLabel } from "./words.js";

function control(name, value, known) {
    if (isLines(name, known)) return linesInput(value, { isAlwaysList: true });
    if (typeof known === "number" || ["territory", "leash"].includes(name)) return numberInput(value);
    return typeof known === "string" ? textInput(value) : jsonInput(value);
}

const shown = value => Array.isArray(value) ? value.map(line => h("li", {}, String(line))) : h("li", {}, typeof value === "object" ? JSON.stringify(value) : String(value));

function store(owner, name, next, changed) {
    const all = { ...owner.with };
    if (next === undefined) delete all[name];
    else all[name] = next;
    if (Object.keys(all).length > 0) owner.with = all;
    else delete owner.with;
    changed();
}

/** All parameters of a tree to fill in. */
export function parametersForm(owner, names, changed) {
    const all = [...new Set([...names, ...Object.keys(owner.with ?? {})])];
    return h("div", { class: "form" }, all.map(name => {
        const [label, hint] = parameterLabel(name);
        const value = { get: () => owner.with?.[name], set: next => store(owner, name, next, changed) };
        return h("label", { class: "field" }, h("span", { class: "label" }, label), control(name, value, owner.with?.[name]), hint && h("span", { class: "hint" }, hint));
    }));
}

/** The same for an attached block: the shared value or the character's own. */
export function overridesForm(owner, defaults, changed) {
    const names = [...new Set([...Object.keys(defaults ?? {}), ...Object.keys(owner.with ?? {})])];
    return h("div", { class: "form" }, names.map(name => {
        const host = h("div", { class: "field", role: "group", "aria-label": parameterLabel(name)[0] });

        function change(next) {
            store(owner, name, next, changed);
            draw();
            host.querySelector("textarea, input")?.focus();
        }

        function draw() {
            const own = owner.with?.[name];
            const value = { get: () => owner.with?.[name], set: next => store(owner, name, next, changed) };
            fill(host, h("span", { class: "label" }, parameterLabel(name)[0], own !== undefined && h("span", { class: "badge strong" }, tr("own")),
                h("button", { type: "button", class: "small quiet", onclick: () => change(own === undefined ? structuredClone(defaults?.[name] ?? []) : undefined) }, own === undefined ? tr("Change for this character") : tr("Back to the shared ones"))),
            own === undefined ? h("ul", { class: "shared-lines" }, shown(defaults[name])) : control(name, value, own));
        }

        draw();
        return host;
    }));
}
