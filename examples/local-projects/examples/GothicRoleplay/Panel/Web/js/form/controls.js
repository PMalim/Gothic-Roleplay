// Single fields: text, number, switch, choice, range, lines, JSON.
import { fill, h, options } from "../dom.js";

export function textInput(value, { placeholder, isLong } = {}) {
    if (isLong) {
        const area = h("textarea", { rows: 2, value: value.get() ?? "", oninput: () => { value.set(area.value === "" ? undefined : area.value); grow(area); } });
        requestAnimationFrame(() => grow(area));
        return area;
    }
    const input = h("input", { value: value.get() ?? "", placeholder, oninput: () => value.set(input.value === "" ? undefined : input.value) });
    return input;
}

function grow(area) {
    area.style.height = "auto";
    if (area.scrollHeight > 0) area.style.height = area.scrollHeight + 2 + "px";
}

export function numberInput(value, { isWhole = false, placeholder, label } = {}) {
    const input = h("input", { type: "number", step: isWhole ? 1 : "any", placeholder, "aria-label": label, value: value.get() ?? "", oninput: () => {
        if (input.value === "" && input.validity.valid) value.set(undefined);
        else if (input.validity.valid) value.set(Number(input.value));
    } });
    return input;
}

/** A switch. isDefaultOn: how it is when the file says nothing. */
export function checkbox(value, text = "", isDefaultOn = false) {
    const input = h("input", { type: "checkbox", role: "switch", checked: value.get() ?? isDefaultOn, onchange: () => {
        value.set(input.checked === isDefaultOn ? undefined : input.checked);
        state.textContent = text || (input.checked ? tr("Yes") : tr("No"));
    } });
    const state = h("span", {}, text || (input.checked ? tr("Yes") : tr("No")));
    return h("label", { class: "switch" }, input, state);
}

/** Several buttons side by side, one of them pressed. */
export function segments(value, entries) {
    const host = h("div", { class: "segments", role: "group" });
    const draw = () => fill(host, entries.map(([id, text]) => h("button", { type: "button", "aria-pressed": String(value.get() === id), onclick: () => { if (value.get() === id) return; value.set(id); draw(); } }, text)));
    draw();
    return host;
}

export function choice(value, entries, { hasEmpty = false, empty = "—" } = {}) {
    const wanted = value.get();
    // The files are read without looking at the case of letters.
    const current = entries.find(([id]) => id.toLowerCase() === String(wanted ?? "").toLowerCase())?.[0] ?? wanted;
    const isKnown = entries.some(([id]) => id === current);
    const select = h("select", { onchange: () => value.set(select.value === "" ? undefined : select.value) },
        (hasEmpty || current === undefined) && h("option", { value: "" }, empty),
        !isKnown && current !== undefined && h("option", { value: current, selected: true }, current),
        options(entries, current));
    return select;
}

/** Texts separated by commas. */
export function namesInput(value) {
    const input = h("input", { value: [value.get() ?? []].flat().join(", "), placeholder: tr("several, separated by commas"), oninput: () => {
        const names = input.value.split(",").map(name => name.trim()).filter(Boolean);
        value.set(names.length === 0 ? undefined : names);
    } });
    return input;
}

/** Numbers separated by commas, e.g. from and to. */
export function numbersInput(value) {
    const input = h("input", { value: (value.get() ?? []).join(", "), placeholder: tr("e.g. 10, 30"), oninput: () => {
        const numbers = input.value.split(",").map(text => text.trim()).filter(Boolean).map(Number);
        const isRight = numbers.every(Number.isFinite);
        input.classList.toggle("invalid", !isRight);
        if (isRight) value.set(numbers.length === 0 ? undefined : numbers);
    } });
    return input;
}

/** A line: one row is one text, more rows are a list a random one is taken from. */
export function linesInput(value, { isAlwaysList = false } = {}) {
    const area = h("textarea", { rows: 2, placeholder: tr("Every line is a separate variant, the game draws one."), value: [value.get() ?? []].flat().join("\n"), oninput: () => {
        const lines = area.value.split("\n").filter(line => line.trim() !== "");
        value.set(lines.length === 0 ? undefined : lines.length === 1 && !isAlwaysList ? lines[0] : lines);
        grow(area);
    } });
    requestAnimationFrame(() => grow(area));
    return area;
}

/** "20" means at least 20; with an upper limit it writes { min, max }. */
export function rangeInput(value) {
    const current = value.get();
    const range = typeof current === "number" ? { min: current } : { ...current };
    const side = (key, text) => {
        const input = h("input", { type: "number", value: range[key] ?? "", placeholder: text, "aria-label": key === "min" ? tr("from") : tr("to"), oninput: () => {
            range[key] = input.value === "" ? undefined : Number(input.value);
            value.set(range.max === undefined ? range.min ?? 0 : range.min === undefined ? { max: range.max } : { min: range.min, max: range.max });
        } });
        return input;
    };
    return h("div", { class: "numbers" }, tr("from"), side("min", tr("no limit")), tr("to"), side("max", tr("no limit")));
}

/** For rare shapes that have no field of their own. */
export function jsonInput(value, example) {
    const input = h("textarea", { class: "mono", rows: 1, spellcheck: "false", placeholder: example, value: value.get() === undefined ? "" : JSON.stringify(value.get()), oninput: () => {
        try {
            const parsed = input.value.trim() === "" ? undefined : JSON.parse(input.value);
            input.classList.remove("invalid");
            value.set(parsed);
        } catch {
            input.classList.add("invalid");
        }
    } });
    return input;
}
