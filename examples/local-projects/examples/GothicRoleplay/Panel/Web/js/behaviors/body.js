// What a character does: steps in order or a ready tree. Shared by a block and an own behaviour of a character.
import { field, fill, group, h } from "../dom.js";
import { bind } from "../form/binding.js";
import { numberInput, segments } from "../form/controls.js";
import { entityInput } from "../form/entity.js";
import { parametersForm } from "./parameters.js";
import { doEditor, whenEditor } from "./steps.js";

const STEPS = "steps";
const TREE = "tree";

export function bodyForm(json, { catalog, changed }) {
    const host = h("div", { class: "form" });
    // Switching the mode and back must not lose what was typed.
    const kept = {};
    let mode = json.tree === undefined ? STEPS : TREE;

    function change(next) {
        for (const key of mode === STEPS ? ["when", "do", "every"] : ["tree", "with"]) {
            kept[key] = json[key];
            delete json[key];
        }
        mode = next;
        for (const key of mode === STEPS ? ["when", "do", "every"] : ["tree", "with"]) if (kept[key] !== undefined) json[key] = kept[key];
        changed();
        draw();
    }

    const steps = () => [
        group(tr("When"), whenEditor(bind(json, "when", changed)), tr("All conditions at once.")),
        group(tr("What it does"), doEditor(bind(json, "do", changed)), tr("One after another, from the top.")),
        field(tr("At most every (s)"), Object.assign(numberInput(bind(json, "every", changed), { placeholder: tr("60, but fight and flight without a break") }), { min: 0 }), tr("0: all the time, as long as the conditions are met.")),
    ];

    const tree = () => [
        group(tr("Tree"), entityInput(bind(json, "tree", () => { changed(); draw(); }), "trees", { isRequired: true }), tr("Trees are arranged in the editor, in the 'Trees' view.")),
        json.tree && parametersForm(json, catalog.treeParameters[json.tree] ?? [], changed),
    ];

    function draw() {
        fill(host, segments({ get: () => mode, set: change }, [[STEPS, tr("Step by step")], [TREE, tr("Ready tree")]]), mode === STEPS ? steps() : tree());
    }

    draw();
    return host;
}
