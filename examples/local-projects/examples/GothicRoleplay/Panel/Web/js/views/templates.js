// The view "Places and groups": named places and how residents from the game are split into groups.
import { deck } from "../content/deck.js";
import { h } from "../dom.js";

export const templates = deck({ title: tr("Places and groups"), base: "places", tabs: [
    {
        id: "places", title: tr("Places"), path: "places.json", section: "places", type: "Place", nameOf: entry => entry.id, subOf: entry => entry.json.kind,
        hint: tr("Named places to which the step 'Goes to a place' of an own behaviour leads, and those the trees look for, e.g. a campfire."),
        groups: [{ title: tr("Place"), fields: ["kind", "slots", "radius"] }, { title: tr("Position"), fields: ["x", "y", "z", "angle"] }],
        make: { title: tr("New place"), start: (_, id) => ({ id, kind: "" }), rename: json => json },
    },
    {
        id: "groups", title: tr("Groups of residents"), path: "groups.json", section: "groups", isWhole: true, empty: [], schema: () => ({ type: "array", items: { $ref: "#/$defs/GroupRule" } }),
        about: () => h("p", { class: "muted", style: { margin: 0 } }, tr("To which group a character from the game goes with the command /khorinis map. The first matching rule wins.")),
    },
] });
