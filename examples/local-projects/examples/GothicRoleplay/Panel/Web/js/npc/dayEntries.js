// Entries of a routine: hours and steps. The same list in the sheet of a character and in a ready routine; the sheet adds
// the place.
import { fill, h } from "../dom.js";
import { bind } from "../form/binding.js";
import { openFlyout } from "../ui/flyout.js";
import { icon } from "../ui/icons.js";
import { daySteps } from "./daySteps.js";
import { hourInput } from "./hours.js";
import { stepsText } from "./stepWords.js";

/** placeOf(task, redraw): the field of the place. show(object): the map next to it. Returns { element, draw }. */
export function dayEntries(day, { catalog, store, placeOf = null, show = null }) {
    const host = h("div", { class: "rows" });
    const opened = new Set();

    function change() {
        store();
        draw();
    }

    function copyFrom(event, task) {
        const others = day.filter(other => other !== task).map(other => ({ id: String(day.indexOf(other)), name: `${other.from}–${other.to}`, help: stepsText(other.do) }));
        openFlyout(event.currentTarget, others, { placeholder: tr("Search an entry"), choose: index => {
            const source = day[Number(index)];
            task.do = structuredClone(source.do ?? []);
            if (placeOf) Object.assign(task, Object.fromEntries(["x", "y", "z", "angle", "point"].filter(key => source[key] !== undefined).map(key => [key, source[key]])));
            change();
        } });
    }

    function entry(task) {
        const hours = h("strong", { class: "when" });
        const what = h("span", { class: "what" });
        const inside = h("div", { class: "inside" });
        const label = () => { hours.textContent = `${task.from}–${task.to}`; what.textContent = stepsText(task.do); };
        const changed = () => { store(); label(); };

        function build() {
            fill(inside,
                h("div", { class: "row" }, h("div", { class: "hour" }, hourInput(task, "from", changed)), "–", h("div", { class: "hour" }, hourInput(task, "to", changed)),
                    day.length > 1 && h("button", { type: "button", class: "small quiet", "aria-haspopup": "listbox", onclick: event => copyFrom(event, task) }, icon("copy"), tr("Copy from another entry"))),
                placeOf?.(task, () => { changed(); build(); }),
                h("h4", {}, tr("Steps, one after another, over and over")),
                daySteps(bind(task, "do", changed), { catalog, place: placeOf && task, show }));
        }

        const box = h("details", { class: "block", open: opened.has(task), ontoggle: () => {
            if (!box.open) opened.delete(task);
            else opened.add(task);
            if (box.open && inside.childElementCount === 0) build();
        } },
            h("summary", {}, icon("chevron"), hours, what,
                h("button", { type: "button", class: "quiet icon-only", "aria-label": tr`Remove the entry ${task.from}-${task.to}`, disabled: day.length === 1, onclick: event => { event.preventDefault(); day.splice(day.indexOf(task), 1); change(); } }, icon("trash"))),
            inside);
        label();
        if (box.open) build();
        return box;
    }

    function add() {
        const last = day.at(-1);
        const { do: _, ...kept } = last ?? (placeOf ? { x: 0, y: 0, z: 0, angle: 0 } : {});
        const task = { ...kept, from: (last?.to ?? "00:00").replace("24:00", "00:00"), to: day[0]?.from ?? "24:00", do: [{ pose: "S_LGUARD" }] };
        day.push(task);
        opened.add(task);
        change();
    }

    function draw() {
        fill(host, day.map(entry), h("div", {}, h("button", { type: "button", class: "small", onclick: add }, icon("add"), tr("Add an entry"))));
    }

    draw();
    return { element: host, draw };
}
