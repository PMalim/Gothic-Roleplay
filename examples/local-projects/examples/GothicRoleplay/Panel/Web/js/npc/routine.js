// Ready routines in the sheet of a character: loading one into its day and saving its day as a routine.
import { attempt, confirmed, dialog, field, h } from "../dom.js";
import { saveEntry } from "../content/api.js";
import { ID_PATTERN, codeFrom } from "../content/ids.js";
import { openFlyout } from "../ui/flyout.js";
import { icon } from "../ui/icons.js";
import { thingName } from "./catalog.js";
import { mainThing, stepsText, withoutPlaces } from "./stepWords.js";

const NOWHERE = { x: 0, y: 0, z: 0, angle: 0 };
const placeOf = ({ x, y, z, angle, point }) => Object.fromEntries(Object.entries({ x, y, z, angle, point }).filter(([, value]) => value !== undefined));

const isSameWork = (one, other) => JSON.stringify(withoutPlaces(one.do)) === JSON.stringify(withoutPlaces(other.do));

/** A place stays with the same activity. A new activity gets the first place of the day, to be corrected on the map. */
function withPlaces(tasks, day) {
    return tasks.map(task => {
        const same = day.find(old => isSameWork(old, task));
        const old = same ?? day.find(old => mainThing(old) === mainThing(task)) ?? day[0] ?? NOWHERE;
        return { ...task, do: structuredClone(same?.do ?? task.do ?? []), ...placeOf(old) };
    });
}

export function routineBar(day, catalog, change) {
    function load(event) {
        const entries = Object.entries(catalog.routineDetails).map(([id, routine]) => ({ id, name: routine.name, help: routine.day.map(task => `${task.from} ${stepsText(task.do)}`).join(", ") }));
        openFlyout(event.currentTarget, entries, { isBig: true, placeholder: tr("Search a routine"), choose: async id => {
            const { name, day: tasks } = catalog.routineDetails[id];
            const known = new Set(day.map(mainThing));
            const fresh = [...new Set(tasks.map(mainThing).filter(thing => !known.has(thing)))];
            const text = fresh.length > 0 ? tr`Then choose a place for: ${fresh.map(thing => thingName(thing) || tr("the rest of the entries")).join(", ")}.` : tr("The places it has now will stay.");
            if (!await confirmed(tr`Load '${name}'?`, tr`It replaces the present day of this character. ${text} Nothing is saved until you click 'Save'.`, tr("Load"))) return;
            day.splice(0, day.length, ...withPlaces(tasks, day));
            change();
        } });
    }

    async function keep() {
        const id = h("input", { name: "id", required: true, pattern: ID_PATTERN });
        const name = h("input", { name: "name", required: true, oninput: () => { id.value = codeFrom(name.value, "routines"); } });
        const values = await dialog(tr("Save as a routine"), [field(tr("Name"), name), field("Id", id, tr("A routine remembers hours and steps, without places."))]);
        if (!values) return;
        if (catalog.routineDetails[values.id]) {
            await attempt(() => Promise.reject(new Error(tr`The routine '${values.id}' already exists.`)));
            return;
        }
        const routine = { name: values.name, day: day.map(task => ({ from: task.from, to: task.to, do: withoutPlaces(task.do) })) };
        if (await attempt(() => saveEntry({ path: "routines.json", id: values.id, version: "" }, "routines", values.id, routine), tr("The routine was saved."))) catalog.routineDetails[values.id] = routine;
    }

    return h("div", { class: "chips" }, h("button", { type: "button", "aria-haspopup": "listbox", onclick: load }, icon("template"), tr("Load a ready routine")), h("button", { type: "button", class: "quiet", onclick: keep }, tr("Save this day as a routine")));
}
