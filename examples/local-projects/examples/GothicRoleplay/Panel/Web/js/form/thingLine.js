// A value in one line: the chosen thing, and right next to it how many or what description.
import { h } from "../dom.js";
import { numberInput } from "./controls.js";
import { entityInput } from "./entity.js";

/** thing: { get, set } of the id. taken(): things used by other rows. rest: fields next to it. */
export function thingLine(thing, source, { empty = tr("Choose..."), taken } = {}, ...rest) {
    const line = h("div", { class: "thing" },
        entityInput(thing, source, { empty, taken, isRequired: true, picked: () => line.querySelector("input")?.focus() }), rest);
    return line;
}

/** A number without which the row means nothing. unit: a word after the field, e.g. "pcs". */
export function amountInput(value, { unit = "", label = tr("How much") } = {}) {
    const input = numberInput({ get: value.get, set: next => { if (next !== undefined) value.set(next); } }, { isWhole: true, label });
    input.required = true;
    return h("span", { class: "amount" }, input, unit && h("span", { class: "muted" }, unit));
}
