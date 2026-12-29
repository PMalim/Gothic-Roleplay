// The tab "Behaviours" in the sheet of a character: attached blocks and its own behaviours, the most important first.
import { get } from "../api.js";
import { attempt, confirmed, dialog, field, fill, h, options } from "../dom.js";
import { bodyForm } from "../behaviors/body.js";
import { overridesForm } from "../behaviors/parameters.js";
import { bodyText, kindName, KINDS } from "../behaviors/words.js";
import { saveEntry } from "../content/api.js";
import { ID_PATTERN, codeFrom } from "../content/ids.js";
import { bind } from "../form/binding.js";
import { textInput } from "../form/controls.js";
import { openFlyout } from "../ui/flyout.js";
import { icon } from "../ui/icons.js";
import { entriesOf } from "./catalog.js";

const DAY = KINDS.findIndex(([kind]) => kind === "Day");

export function behaviorsEditor(list, key, { catalog, changed, professionOf }) {
    const element = h("section", { class: "block" });
    const opened = new Set();
    const blockOf = behavior => behavior.block && catalog.blockDetails[behavior.block];

    /** What the block says without own lines: its values, and where it has none, those of the profession. */
    function sharedLines(block) {
        const said = catalog.professionDetails[professionOf()]?.with ?? {};
        const asked = catalog.treeParameters[block.tree] ?? [];
        return { ...Object.fromEntries(asked.filter(name => name in said).map(name => [name, said[name]])), ...block.with };
    }

    function change() {
        changed();
        draw();
    }

    // The day never lets anything below it start, so a new thing goes above the first one of a later kind.
    const rankOf = behavior => behavior.block ? KINDS.findIndex(([kind]) => kind === (blockOf(behavior)?.kind ?? "Other")) : DAY - 1;

    function add(item) {
        const rank = rankOf(item) > DAY ? DAY - 1 : rankOf(item);
        const later = list.findIndex(behavior => rankOf(behavior) > rank && rankOf(behavior) <= DAY);
        const at = later < 0 ? list.length : later;
        list.splice(at, 0, item);
        change();
        const row = element.querySelectorAll(".story")[at];
        row.scrollIntoView({ block: "nearest" });
        return row;
    }

    function pickBlock(event) {
        const entries = KINDS.flatMap(([kind, group]) => Object.entries(catalog.blockDetails).filter(([, block]) => (block.kind ?? "Other") === kind)
            .map(([id, block]) => ({ id, name: `${id} (${block.name})`, help: block.about, group })));
        openFlyout(event.currentTarget, entries, {
            isBig: true, isMulti: true, placeholder: tr("Search a block"), chosen: () => new Set(list.map(behavior => behavior.block)),
            choose: id => {
                const at = list.findIndex(behavior => behavior.block === id);
                if (at < 0) add({ block: id });
                else if (!list[at].with) { list.splice(at, 1); change(); }
            },
        });
    }

    function addOwn() {
        const own = { name: tr("New behaviour"), do: [] };
        opened.add(own);
        const name = add(own).querySelector(".editor input");
        name.focus();
        name.select();
    }

    function copyFrom(event) {
        openFlyout(event.currentTarget, entriesOf("npcs").filter(entry => entry.id !== key), { placeholder: tr("Copy from whom?"), choose: async other => {
            const npc = await attempt(() => get("npc", { key: other }));
            const theirs = (npc?.file?.json ?? npc?.resident)?.behaviors;
            if (!theirs) return;
            if (list.length > 0 && !await confirmed(tr("Replace the behaviours?"), tr("This character gets a copy of the other one's behaviours, and its present ones disappear from the list. Nothing is saved until you click 'Save'."), tr("Replace"))) return;
            list.splice(0, list.length, ...structuredClone(theirs));
            change();
        } });
    }

    /** A copy of a block for this character only: from now on it does not change together with the block. */
    function makeOwn(index) {
        const { name, tree, with: shared, when, do: steps, every } = structuredClone(blockOf(list[index]));
        const own = Object.fromEntries(Object.entries({ name, tree, with: shared || list[index].with ? { ...shared, ...list[index].with } : undefined, when, do: steps, every }).filter(([, value]) => value !== undefined));
        opened.add(own);
        list[index] = own;
        change();
    }

    async function makeBlock(index) {
        const own = list[index];
        const id = h("input", { name: "id", required: true, pattern: ID_PATTERN, value: codeFrom(own.name ?? "", "blocks") });
        const name = h("input", { name: "name", required: true, value: own.name ?? "", oninput: () => { id.value = codeFrom(name.value, "blocks"); } });
        const values = await dialog(tr("Save as a ready block"), [field(tr("Name"), name), field(tr("Kind"), h("select", { name: "kind" }, options(KINDS, "Other"))),
            field(tr("What it does then"), h("input", { name: "about", value: "" }), tr("One sentence, seen when choosing a block.")), field("Id", id)]);
        if (!values) return;
        if (catalog.blockDetails[values.id]) {
            await attempt(() => Promise.reject(new Error(tr`The block '${values.id}' already exists.`)));
            return;
        }
        const block = { ...structuredClone(own), name: values.name, kind: values.kind, about: values.about };
        const saved = await attempt(() => saveEntry({ path: "blocks.json", id: values.id, version: "" }, "blocks", values.id, block), tr("The block was saved. Now save the character too."));
        if (!saved) return;
        catalog.blockDetails[values.id] = block;
        catalog.blocks[values.id] = values.name;
        list[index] = { block: values.id };
        change();
    }

    function details(behavior, index) {
        if (!behavior.block) {
            return [field(tr("Name"), textInput(bind(behavior, "name", changed))), bodyForm(behavior, { catalog, changed }),
                h("div", { class: "chips" }, h("button", { type: "button", class: "small", onclick: () => makeBlock(index) }, icon("template"), tr("Save as a ready block")))];
        }
        const block = blockOf(behavior);
        if (!block) return h("p", { class: "error" }, tr`The block '${behavior.block}' no longer exists. Remove it from the list.`);
        return [!block.tree && h("p", { class: "muted", style: { margin: 0 } }, bodyText(block) + "."), overridesForm(behavior, sharedLines(block), changed),
            h("div", { class: "chips" }, h("button", { type: "button", class: "small", onclick: () => { location.hash = "#/behaviors/blocks/" + encodeURIComponent(behavior.block); } }, tr("Open the shared block")),
                h("button", { type: "button", class: "small", onclick: () => makeOwn(index) }, icon("copy"), tr("Turn into an own one")))];
    }

    function move(index, step) {
        [list[index], list[index + step]] = [list[index + step], list[index]];
        change();
    }

    function row(behavior, index) {
        const block = blockOf(behavior);
        const title = block ? `${behavior.block} (${block.name})` : behavior.name ?? behavior.tree ?? behavior.block ?? tr("Behaviour");
        const isOpen = opened.has(behavior);
        const own = Object.keys(behavior.with ?? {}).length;
        const act = (name, label, onclick, disabled = false) => h("button", { type: "button", class: "quiet icon-only", "aria-label": `${label}: ${title}`, title: label, disabled, onclick }, icon(name));
        return h("div", { class: "story" },
            h("div", { class: "behavior-head" },
                h("button", { type: "button", class: "head", "aria-expanded": String(isOpen), onclick: () => { if (!opened.delete(behavior)) opened.add(behavior); draw(); } }, icon("chevron"),
                    h("span", { class: "what" }, h("span", {}, `${index + 1}. ${title}`), h("span", { class: "hint" }, block?.about ?? bodyText(behavior))),
                    h("span", { class: "badge" + (behavior.block ? "" : " strong") }, behavior.block ? kindName(block?.kind) : tr("own")),
                    behavior.block && own > 0 && h("span", { class: "badge strong" }, tr("own lines"))),
                act("upper", tr("Higher"), () => move(index, -1), index === 0), act("lower", tr("Lower"), () => move(index, 1), index === list.length - 1),
                act("close", tr("Remove"), () => { opened.delete(behavior); list.splice(index, 1); change(); })),
            isOpen && h("div", { class: "editor" }, details(behavior, index)));
    }

    function draw() {
        fill(element, h("header", {}, h("h3", {}, tr("What it does")), h("span", { class: "space" }), h("button", { type: "button", class: "quiet", "aria-haspopup": "listbox", onclick: copyFrom }, icon("copy"), tr("Copy from another character"))),
            h("div", { class: "hint" }, tr("The most important first: when something higher has a reason to start, it interrupts what is lower. That is why the fight is at the top and the day at the bottom.")),
            h("div", { class: "rows" }, list.map(row), list.length === 0 && h("p", { class: "muted", style: { margin: 0 } }, tr("This character does nothing, it only stands. Attach ready blocks or add its own behaviour."))),
            h("div", { class: "chips" }, h("button", { type: "button", class: "primary", "aria-haspopup": "listbox", onclick: pickBlock }, icon("add"), tr("Attach a ready block")), h("button", { type: "button", onclick: addOwn }, icon("add"), tr("Own behaviour"))));
    }

    draw();
    return element;
}
