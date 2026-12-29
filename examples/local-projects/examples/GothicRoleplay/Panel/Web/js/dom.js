// h("button", { class: "primary", onclick }, "Text"): an element with events and children. A text is never HTML.
export function h(tag, props = {}, ...children) {
    const element = document.createElement(tag);
    for (const [name, value] of Object.entries(props)) {
        if (value === undefined || value === null || value === false) continue;
        if (name.startsWith("on")) element.addEventListener(name.slice(2), value);
        else if (name === "value" || name === "checked" || name === "disabled") element[name] = value;
        else if (name === "style") Object.assign(element.style, value);
        else element.setAttribute(name, value === true ? "" : value);
    }
    element.append(...children.flat(Infinity).filter(child => child !== null && child !== undefined && child !== false));
    return element;
}

export function fill(host, ...children) {
    host.replaceChildren(...children.flat(Infinity).filter(Boolean));
    return host;
}

export function options(entries, chosen) {
    return entries.map(([value, text]) => h("option", { value, selected: value === chosen }, text));
}

export function toast(text, kind = "good") {
    const box = h("div", { class: "toast " + kind }, text);
    document.getElementById("toasts").append(box);
    setTimeout(() => box.remove(), kind === "bad" ? 9000 : 4000);
}

/** Does something and shows its result or error. Returns null when it failed. */
export async function attempt(work, done) {
    try {
        const result = await work();
        const text = typeof done === "function" ? done(result) : done;
        if (text) toast(text);
        for (const note of result?.notes ?? []) toast(note, "note");
        return result ?? {};
    } catch (error) {
        toast(error.message, "bad");
        return null;
    }
}

/** A window with fields; returns their values, or null when cancelled. */
export function dialog(title, fields, { confirm = tr("Save"), danger = false, wide = false } = {}) {
    return new Promise(resolve => {
        const submit = h("button", { class: danger ? "danger" : "primary", value: "ok" }, confirm);
        const form = h("form", { method: "dialog" },
            h("h2", {}, title),
            fields,
            h("div", { class: "buttons" }, h("button", { value: "", formnovalidate: true }, tr("Cancel")), submit));
        const box = h("dialog", { class: wide ? "wide" : "" }, form);
        box.addEventListener("close", () => {
            const isConfirmed = box.returnValue === "ok";
            const values = Object.fromEntries([...form.elements].filter(field => field.name)
                .map(field => [field.name, field.type === "checkbox" ? field.checked : field.value]));
            box.remove();
            resolve(isConfirmed ? values : null);
        });
        // Enter must confirm, not press the first button (Cancel).
        form.addEventListener("keydown", event => {
            if (event.key === "Enter" && event.target.matches("input")) {
                event.preventDefault();
                form.requestSubmit(submit);
            }
        });
        document.body.append(box);
        box.showModal();
        (form.querySelector("input, select, textarea") ?? submit).focus();
    });
}

export const confirmed = (title, text, confirm) => dialog(title, h("p", {}, text), { confirm, danger: true });

export function field(label, control, hint) {
    return h("label", { class: "field" }, h("span", { class: "label" }, label), control, hint && h("span", { class: "hint" }, hint));
}

/** Like field, but for several buttons: a click on the name must not press the first of them. */
export function group(label, control, hint) {
    return h("div", { class: "field", role: "group", "aria-label": label }, h("span", { class: "label" }, label), control, hint && h("span", { class: "hint" }, hint));
}

export function facts(entries) {
    return h("dl", { class: "facts" }, entries.filter(entry => entry && entry[1] !== null && entry[1] !== undefined && entry[1] !== "")
        .map(([name, value]) => [h("dt", {}, name), h("dd", {}, value)]));
}

export function tabs(entries, chosen, choose) {
    return h("div", { class: "tabs", role: "tablist" }, entries.map(([id, text]) =>
        h("button", { type: "button", role: "tab", "aria-selected": String(id === chosen), onclick: () => choose(id) }, text)));
}
