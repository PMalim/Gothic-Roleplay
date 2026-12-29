// "When" and "what it does" of an own behaviour: the same rows of type + value as requirements and actions of dialogues.
import { h } from "../dom.js";
import { bind } from "../form/binding.js";
import { choice, linesInput, numberInput, textInput } from "../form/controls.js";
import { entityInput } from "../form/entity.js";
import { typedRows } from "../form/typedRows.js";

const plain = text => () => h("span", { class: "plain" }, text);
const yesNo = (yes, no) => value => choice({ get: () => String(value.get()), set: next => value.set(next === "true") }, [["true", yes], ["false", no]]);
const thing = source => value => entityInput(value, source, { isRequired: true });
const required = input => { input.required = true; return input; };
const amount = (unit, limits = {}) => value => h("div", { class: "amount" }, required(Object.assign(numberInput(value), { min: 0.1, ...limits })), unit);

function hours(value) {
    const side = index => {
        const now = value.get()[index];
        const input = h("input", { type: "time", required: true, "aria-label": index === 0 ? tr("from") : tr("to"), value: now === "24:00" ? "00:00" : now, onchange: () => {
            if (input.value) value.set(value.get().with(index, input.value));
        } });
        return input;
    };
    return h("div", { class: "numbers" }, tr("from"), side(0), tr("to"), side(1));
}

const WHEN = [
    { key: "playerWithin", group: tr("Player"), title: tr("The player is close"), start: 4, control: amount(tr("metres")) },
    { key: "playerArmed", group: tr("Player"), title: tr("The player holds a weapon"), start: true, control: yesNo(tr("Yes"), tr("No, the weapon is sheathed")) },
    { key: "attitude", group: tr("Player"), title: tr("Attitude to the player"), start: "Friend", control: value => choice(value, [["Friend", tr("friendly")], ["Neutral", tr("neutral")], ["Cold", tr("distrustful")], ["Hostile", tr("hostile")]]) },
    { key: "uses", group: tr("Time"), title: tr("Uses now"), help: tr("An object, an item or a pose from the routine."), start: undefined, control: thing("things") },
    { key: "hours", group: tr("Time"), title: tr("Hours"), start: ["20:00", "06:00"], control: hours },
    { key: "enemy", group: tr("Fight"), title: tr("Sees an enemy"), start: true, control: yesNo(tr("Yes"), tr("No")) },
    { key: "attacked", group: tr("Fight"), title: tr("Somebody hit it"), start: true, control: yesNo(tr("Yes"), tr("No")) },
    { key: "healthBelow", group: tr("Fight"), title: tr("Is wounded"), help: tr("Less health left than this."), start: 30, control: amount("%", { max: 100 }) },
    { key: "chance", group: tr("Luck"), title: tr("Chance"), help: tr("Drawn at every occasion."), start: 50, control: amount("%", { max: 100 }) },
];

const DO = [
    { key: "say", group: tr("Player"), title: tr("Says"), start: undefined, control: value => required(linesInput(value, { isAlwaysList: true })) },
    { key: "lookAtPlayer", group: tr("Player"), title: tr("Turns to the player"), start: true, control: plain(tr("Must see the player.")) },
    { key: "animation", group: tr("Move"), title: tr("Makes a move"), help: tr("Animation name from the game."), start: "T_GREETNOV", control: value => required(textInput(value)) },
    { key: "useItem", group: tr("Move"), title: tr("Uses an item"), help: tr("E.g. sweeps with a broom. Gets it by itself."), start: undefined, control: thing("items") },
    { key: "goTo", group: tr("Move"), title: tr("Goes to a place"), help: tr("The list is in 'Places and groups'."), start: undefined, control: thing("places") },
    { key: "wander", group: tr("Move"), title: tr("Walks around nearby"), start: 5, control: amount(tr("metres")) },
    { key: "wait", group: tr("Move"), title: tr("Waits"), start: 3, control: amount(tr("seconds")) },
    { key: "callHelp", group: tr("Fight"), title: tr("Calls for help"), start: true, control: plain(tr("Its people come running.")) },
    { key: "fight", group: tr("Fight"), title: tr("Fights the enemy"), start: true, control: plain(tr("With its own weapon, as long as it sees the enemy.")) },
    { key: "flee", group: tr("Fight"), title: tr("Flees"), start: true, control: plain(tr("From whoever threatens it.")) },
    { key: "sheathe", group: tr("Fight"), title: tr("Sheathes the weapon"), start: true, control: plain(tr("If it holds one.")) },
    { key: "tree", group: tr("For experts"), title: tr("Does what the tree says"), start: undefined, control: thing("trees") },
];

const editor = (rows, types, store, words) => typedRows({
    rows, types: types.map(type => ({ ...type, isMany: words.isMany })), store,
    startOf: type => structuredClone(type.start), valueOf: (type, row) => type ? type.control(bind(row, "content", store)) : h("code", {}, JSON.stringify(row.content)), ...words,
});

export function whenEditor(value) {
    const rows = Object.entries(value.get() ?? {}).map(([key, content]) => ({ key, content }));
    return editor(rows, WHEN, () => value.set(rows.length === 0 ? undefined : Object.fromEntries(rows.map(row => [row.key, row.content]))),
        { add: tr("Add a condition"), placeholder: tr("What has to be met?"), empty: tr("No conditions, so always.") });
}

export function doEditor(value) {
    const rows = (value.get() ?? []).flatMap(step => Object.entries(step)).map(([key, content]) => ({ key, content }));
    return editor(rows, DO, () => value.set(rows.map(row => ({ [row.key]: row.content }))), { add: tr("Add a step"), placeholder: tr("What should it do?"), isMany: true });
}
