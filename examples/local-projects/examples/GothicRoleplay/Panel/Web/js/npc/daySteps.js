// What a character does in one entry of its routine: steps in order, over and over. Each tells directly which MDS object,
// item or animation it uses.
import { fill, h } from "../dom.js";
import { bind } from "../form/binding.js";
import { choice, linesInput, numberInput } from "../form/controls.js";
import { entityChips, entityInput } from "../form/entity.js";
import { typedRows } from "../form/typedRows.js";
import { pickPlace } from "../map/pick.js";
import { icon } from "../ui/icons.js";
import { technical } from "./catalog.js";
import { objectInput, objectNote } from "./objects.js";
import { kindOf } from "./stepWords.js";

const plain = text => h("span", { class: "plain" }, text);

/** From-to in seconds. "From" alone is a constant time. */
function timeInput(value, usual) {
    const now = [...(value.get() ?? [])];
    const side = index => {
        const input = numberInput({ get: () => now[index], set: next => { now[index] = next; store(); } }, { label: index === 0 ? tr("seconds from") : tr("seconds to"), placeholder: usual?.[index] });
        input.min = 1;
        input.required = !usual && index === 0;
        // Before the field reads the number: an old complaint would make it refuse the corrected one.
        input.addEventListener("input", () => to.setCustomValidity(""), { capture: true });
        return input;
    };
    const from = side(0);
    const to = side(1);

    function store() {
        const isBackwards = now[1] !== undefined && (now[0] === undefined || now[1] < now[0]);
        to.setCustomValidity(isBackwards ? tr("'to' cannot be less than 'from'") : "");
        if (!isBackwards) value.set(now[0] === undefined ? undefined : now[1] === undefined ? [now[0]] : [...now]);
    }

    return h("div", { class: "seconds" }, tr("from"), from, tr("to"), to, "s");
}

function movesInput(value) {
    const mark = () => host.querySelector(":scope > button").toggleAttribute("data-missing", !value.get()?.length);
    const host = entityChips({ get: value.get, set: next => { value.set(next); mark(); } }, "moves", { isAlwaysList: true, add: tr("Add a move") });
    mark();
    return host;
}

// settings: which additional settings make sense. usual: the time when nobody gives one.
const TYPES = [
    { key: "mob", group: tr("Uses"), title: tr("Object (MDS)"), help: tr("A piece of furniture or equipment standing in the world. Takes the nearest one."), start: undefined, settings: ["otherwise", "state"], usual: [60, 120] },
    { key: "item", group: tr("Uses"), title: tr("Item in hand"), help: tr("E.g. sweeps with a broom. Gets it by itself."), start: undefined, settings: ["state"], usual: [30, 60] },
    { key: "pose", group: tr("Animation"), title: tr("Pose"), help: tr("Takes the whole given time."), start: undefined, settings: [], usual: [60, 120] },
    { key: "animation", group: tr("Animation"), title: tr("Move"), help: tr("Played once. Of several the game draws one."), start: undefined, settings: [], usual: [4] },
    { key: "wander", group: tr("Other"), title: tr("Strolls"), start: 5, settings: [] },
    { key: "say", group: tr("Other"), title: tr("Says"), start: undefined, settings: [] },
    { key: "chat", group: tr("Other"), title: tr("Says something from the day block"), help: tr("The list 'What it says at work' on the Behaviours tab."), start: true, settings: [] },
    { key: "drawWeapon", group: tr("Other"), title: tr("Draws a weapon"), start: true, settings: [] },
    { key: "wait", group: tr("Other"), title: tr("Waits"), start: [3, 8], settings: [] },
].map(type => ({ ...type, isMany: true }));

/** place: the place of the entry; null in a ready routine, which has no places. show(object) shows the object on the map. */
export function daySteps(value, { catalog, place = null, show = null }) {
    const rows = (value.get() ?? []).map(step => ({ key: kindOf(step), content: step }));
    const store = () => value.set(rows.map(row => row.content));
    const bindThing = (step, key) => ({ get: () => step[key], set: next => { step[key] = next; store(); } });

    function thing(type, step, value, refresh) {
        switch (type.key) {
            case "mob": return objectInput(value, catalog, () => step.at ?? place, refresh);
            case "item": return entityInput(value, "items", { isRequired: true });
            case "pose": return entityInput(value, "poses", { isRequired: true });
            case "animation": return movesInput(value);
            case "wander": return h("div", { class: "amount" }, tr("up to"), Object.assign(numberInput(value), { min: 0.5, required: true }), tr("metres from the place"));
            case "say": return Object.assign(linesInput(value, { isAlwaysList: true }), { required: true });
            case "wait": return timeInput(value);
            case "chat": return plain(tr("A random line."));
            default: return plain(tr("Its own, e.g. for training."));
        }
    }

    function placeSetting(step, refresh) {
        const pick = async () => {
            const chosen = await pickPlace(tr("Where does it do this step?"), step.at ?? (Number.isFinite(place.x) ? place : null));
            if (!chosen) return;
            step.at = { angle: step.at?.angle ?? 0, ...chosen };
            store();
            refresh();
        };
        const numbers = step.at && h("div", { class: "numbers" }, [["x", "x"], ["y", tr("height")], ["z", "z"], ["angle", tr("direction")]].map(([key, label]) =>
            h("label", { class: "field grow" }, h("span", { class: "label" }, label), numberInput({ get: () => step.at[key], set: next => { step.at[key] = next ?? 0; store(); } }))));
        return h("div", { class: "field" }, h("span", { class: "label" }, tr("Place of the step")),
            h("div", { class: "chips" }, plain(step.at ? tr("Own:") : tr("The same as the entry.")), h("button", { type: "button", class: "small", onclick: pick }, icon("pin"), step.at ? tr("Change on the map") : tr("Point at another")),
                step.at && h("button", { type: "button", class: "small quiet", onclick: () => { delete step.at; store(); refresh(); } }, tr("Back to the place of the entry"))), numbers);
    }

    function settings(type, step, refresh) {
        const labelled = (label, input, hint) => h("label", { class: "field" }, h("span", { class: "label" }, label), input, hint && h("span", { class: "hint" }, hint));
        const poses = Object.entries(catalog.poses).map(([id, name]) => [id, technical(id, name)]);
        return [
            type.settings.includes("otherwise") && labelled(tr("When the object is missing or taken"), choice(bind(step, "otherwise", changed), poses, { hasEmpty: true, empty: tr("Skips this step") })),
            h("div", { class: "numbers" },
                type.settings.includes("state") && labelled(tr("State of the animation"), Object.assign(numberInput(bind(step, "state", changed), { isWhole: true, placeholder: "1" }), { min: 0 }), tr("S0, S1, S2 from the MDS file")),
                labelled(tr("Chance in %"), Object.assign(numberInput(bind(step, "chance", changed), { placeholder: "100" }), { min: 1, max: 100 }), tr("Whether it does this in this round"))),
            place && placeSetting(step, refresh),
        ];

        function changed() {
            store();
            refresh(false);
        }
    }

    const settingsText = step => [step.otherwise && tr`when taken: ${step.otherwise}`, step.state !== undefined && tr`state ${step.state}`,
        step.chance !== undefined && tr`chance ${step.chance}%`, step.at && tr("own place")].filter(Boolean).join(", ");

    function stepForm(type, row) {
        const step = row.content;
        const note = h("div");
        const what = h("span", { class: "what" });
        const inside = h("div", { class: "inside form" });
        const refresh = (isWhole = true) => {
            fill(note, type.key === "mob" && objectNote(catalog, step.mob, step.at ?? place, show));
            what.textContent = settingsText(step) || tr("More settings");
            if (isWhole) fill(inside, settings(type, step, refresh));
        };
        refresh();
        return h("div", { class: "step" },
            h("div", { class: "main" }, thing(type, step, bindThing(step, type.key), refresh), type.usual && timeInput(bind(step, "seconds", store), type.usual)),
            note, h("details", { class: "part" }, h("summary", {}, icon("chevron"), what), inside));
    }

    return typedRows({
        rows, types: TYPES, store, isOrdered: true, valueOf: stepForm,
        startOf: type => ({ [type.key]: structuredClone(type.start) }),
        add: tr("Add a step"), placeholder: tr("What should it do?"), empty: tr("No steps: stands in place."),
    });
}
