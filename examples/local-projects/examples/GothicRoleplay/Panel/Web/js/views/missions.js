// The view "Missions": what has to be done and what one gets. A dialogue gives and receives them.
import { deck } from "../content/deck.js";
import { h } from "../dom.js";
import { gameName, technical } from "../npc/catalog.js";
import { missionForm } from "../missions/form.js";

/** What is happening now on a saved field. */
function fieldNow(entry, catalog) {
    const state = catalog.fieldStates[entry.id];
    if (!state) return null;
    const isWorked = (entry.json.workers ?? []).length > 0;
    const alive = state.workers.filter(worker => !worker.isDead);
    const people = state.workers.map(worker => worker.name + (worker.isDead ? tr(" (dead)") : "")).join(", ");
    const text = !isWorked ? tr("Grows by itself.")
        : state.workers.length === 0 ? tr("Nobody on the list has a place here in the routine, so nothing grows back.")
        : alive.length === 0 ? tr`There is nobody to work: ${people}. Nothing grows back.`
        : state.working.length > 0 ? tr`Working: ${state.working.join(", ")}. What was gathered grows back.`
        : tr`Nobody works now, so nothing grows back. It is tended by: ${people}.`;
    const soil = state.soil === null || state.soil === undefined ? "" : tr`Soil: ${state.soil} of 100, growth ${state.growth}%. `;
    return h("p", { class: alive.length === 0 && isWorked ? "error" : "muted", style: { margin: 0 } }, tr`Grown ${state.grown} of ${(entry.json.points ?? []).length}. ${soil}${text}`);
}

export const missions = deck({ title: tr("Missions"), base: "missions", tabs: [
    {
        id: "missions", title: tr("Missions"), path: "missions.json", section: "missions", form: missionForm,
        hint: tr("A mission is a goal and a reward. It is given by a dialogue with the action 'Give the mission' and ended by a dialogue with the action 'End the mission'. Choose a mission or make a new one."),
        nameOf: entry => entry.json.title,
        make: { title: tr("New mission"), start: title => ({ title, reward: { gold: 50 } }), rename: (json, title) => ({ ...json, title }) },
    },
    {
        id: "fields", title: tr("Fields to gather from"), path: "missions.json", section: "fields", type: "ItemField",
        hint: tr("Items grow by themselves on a field and anybody can gather them. What was gathered grows back as long as one of the workers is alive and works on the field."),
        groups: [{ title: tr("What grows"), fields: ["item", "respawnSeconds", "area"] }, { title: tr("Who tends it"), hint: tr("When all workers die, the field stops growing back. The place of work is set in the routine of the character."), fields: ["workers", "workRadius"] }, { title: tr("Work of players"), hint: tr("Leave it empty when nobody can work here. The state of the soil goes from 0 to 100, and at 50 everything grows at the usual pace."), fields: ["work"] }, { title: tr("Where"), fields: ["points"] }],
        nameOf: entry => technical(entry.json.item ?? entry.id, gameName("items", entry.json.item)), subOf: entry => entry.id,
        about: fieldNow,
        make: { title: tr("New field"), start: () => ({}), rename: json => json },
    },
] });
