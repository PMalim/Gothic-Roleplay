// What the tabs of a sheet share: sending a change and fields that save themselves.
import { post } from "../api.js";
import { attempt, h } from "../dom.js";

/** who: { key } of a character or { id } of somebody on the server. reload(): after every change. */
export function changing(who, reload) {
    return async (act, body = {}) => {
        const isDone = await attempt(() => post("player/act", { ...who, act, ...body }), result => result.text);
        await reload();
        return isDone !== null;
    };
}

/** A number saved on Enter or on leaving the field. */
export function numberField(label, value, save, { min = -100, max = 100 } = {}) {
    const input = h("input", { type: "number", class: "value", min, max, step: 1, value, "aria-label": label, onchange: () => {
        if (input.value === "" || !input.checkValidity()) {
            input.reportValidity();
            return;
        }
        save(Number(input.value));
    } });
    return input;
}

/** Two columns of cards, each packed on its own; one under the other in a narrow window. */
export const columns = (...sides) => h("div", { class: "packed" }, sides.map(cards => h("div", {}, cards)));

export const section = (title, ...children) => h("section", {}, h("h2", {}, title), children);
export const nothing = text => h("p", { class: "muted" }, text);

export function table(heads, rows) {
    return h("div", { class: "wide-table" }, h("table", {}, h("thead", {}, h("tr", {}, heads.map(head => h("th", {}, head)))), h("tbody", {}, rows)));
}
