// Rewards and goals of a mission as a list: type, thing, how many. In the file every type has its own field.
import { h } from "../dom.js";
import { bind } from "../form/binding.js";
import { textInput } from "../form/controls.js";
import { amountInput, thingLine } from "../form/thingLine.js";
import { typedRows } from "../form/typedRows.js";

// How a field of the file turns into rows ({ id, amount, text }) and back.
const number = { read: value => value ? [{ amount: value }] : [], write: ([row]) => row?.amount };
const single = { read: value => value ? [{ id: value }] : [], write: ([row]) => row?.id };
const pairsOf = field => ({ isMany: true, read: value => Object.entries(value ?? {}).map(([id, content]) => ({ id, [field]: content })), write: rows => Object.fromEntries(rows.map(row => [row.id, row[field] ?? ""])) });
const targets = {
    isMany: true,
    read: value => (value ?? []).map(({ target, count = 1, name }) => ({ id: target, amount: count, text: name })),
    write: rows => rows.map(({ id, amount, text }) => ({ target: id, ...(text ? { name: text } : {}), count: amount })),
};

const crafts = {
    isMany: true,
    read: value => (value ?? []).map(({ recipe, count = 1, name }) => ({ id: recipe, amount: count, text: name })),
    write: rows => rows.map(({ id, amount, text }) => ({ recipe: id, ...(text ? { name: text } : {}), count: amount })),
};

export const REWARDS = [
    { key: "gold", title: tr("Gold"), unit: "szt.", first: 10, ...number },
    { key: "experience", title: tr("Experience"), unit: tr("points"), first: 50, help: tr("Levels come from it, and learning points from levels."), ...number },
    { key: "items", title: tr("Item"), source: "items", unit: "szt.", first: 1, ...pairsOf("amount") },
    { key: "affinity", title: tr("Affinity of the receiver"), unit: tr("points"), first: 10, help: tr("How much the character who receives the mission likes the player. Up to 100."), ...number },
    { key: "reputation", title: tr("Relation with its group"), unit: tr("points"), first: 5, help: tr("E.g. with the whole farm. A part also goes to allies."), ...number },
];

export const GOALS = [
    { key: "needs", title: tr("Bring an item"), source: "items", unit: "szt.", first: 1, help: tr("It disappears when the mission is handed in."), ...pairsOf("amount") },
    { key: "kills", title: tr("Defeat somebody"), source: "targets", unit: tr("times"), first: 1, note: tr("Name in the journal"), help: tr("One character, every one of this type or a whole faction."), ...targets },
    { key: "crafts", title: tr("Make something"), source: "recipes", unit: "szt.", first: 1, note: tr("Name in the journal"), help: tr("Only pieces made during the mission count."), ...crafts },
    { key: "tasks", title: tr("Hold the dialogue"), source: "dialogues", note: tr("Description in the journal"), help: tr("E.g. talk to Hilda."), ...pairsOf("text") },
    { key: "field", title: tr("Field to gather from"), source: "fields", help: tr("Not a goal, only a hint on which field the needed item grows."), ...single },
];

/** target: an object of the file, e.g. json.reward. */
export function partsEditor(types, target, context, words) {
    const rows = types.flatMap(type => type.read(target[type.key]).map(content => ({ key: type.key, content })));

    function store() {
        for (const type of types) {
            // A row without its thing waits; the form does not let it be saved.
            const ready = rows.filter(row => row.key === type.key && (!type.source || row.content.id)).map(row => row.content);
            if (ready.length === 0) delete target[type.key];
            else target[type.key] = type.write(ready);
        }
        context.changed();
    }

    function valueOf(type, row) {
        const part = name => bind(row.content, name, store);
        const taken = () => rows.filter(other => other !== row && other.key === row.key).map(other => other.content.id);
        const fields = [
            type.first !== undefined && amountInput(part("amount"), { unit: type.unit }),
            type.note && Object.assign(textInput(part("text"), { placeholder: type.note }), { ariaLabel: type.note }),
        ];
        return type.source ? thingLine(part("id"), type.source, { taken }, fields) : h("div", { class: "thing" }, fields);
    }

    return typedRows({
        ...words, rows, types, store, valueOf,
        startOf: type => type.first === undefined ? {} : { amount: type.first },
        isAlike: (old, next) => !!old.source && old.source === next.source,
    });
}
