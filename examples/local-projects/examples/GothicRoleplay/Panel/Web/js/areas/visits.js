// "Beasts that come here": when, who, and what one gets for killing them.
import { post } from "../api.js";
import { codeFrom, freeCode, withoutPrefix } from "../content/ids.js";
import { attempt, h } from "../dom.js";
import { objectForm, typed } from "../form/schema.js";
import { icon } from "../ui/icons.js";
import { talkPart } from "./talk.js";

const FIELDS = ["name", "who", "scheme", "hours", "chance", "players", "minutes", "startText", "gold", "reputation"];

export function visitsSection(tools) {
    const { draft, book } = tools;
    const beasts = draft.area.json.beasts ?? {};
    const add = () => {
        const id = freeCode(book.visitIds(draft), codeFrom(`${withoutPrefix(draft.area.entry.id, "areas")}_${tr("wolves")}`, "visits"));
        draft.area.json.beasts = { ...beasts, [id]: { name: tr("Wolves"), who: { "npc:wolf": 3 }, scheme: "NPC_AI_MOB_AGGRESSIVE", hours: ["20:00", "04:00"], chance: 0.5, players: 1, minutes: 20, startText: tr`Wolves are howling: ${draft.area.json.name}!`, gold: 15, reputation: 1 } };
        tools.changed();
        tools.redraw(id);
    };
    return h("section", { class: "block" },
        h("header", {}, h("h3", {}, tr("Beasts that come here"))),
        h("div", { class: "hint" }, tr("On some days, at a random hour, they appear somewhere inside the outline.")),
        Object.entries(beasts).map(([id, visit]) => visitCard(id, visit, tools)),
        h("div", {}, h("button", { type: "button", class: "small", onclick: add }, icon("add"), tr("Add a visit of beasts"))));
}

function visitCard(id, visit, tools) {
    const { draft, catalog } = tools;
    const now = tools.state().visits?.[id];
    const total = Object.values(visit.who ?? {}).reduce((sum, count) => sum + count, 0);
    const about = catalog.mobs.schemes.find(scheme => scheme.id === visit.scheme)?.about;
    return h("details", { class: "block", open: tools.isOpen(id), ontoggle: event => tools.keepOpen(id, event.target.open) },
        h("summary", {}, icon("chevron"), h("span", { class: "what" }, visit.name || id, h("span", { class: "muted" }, ` ×${total}, ${(visit.hours ?? []).join("–")}`)),
            now && h("span", { class: "badge" }, tr`here: ${now.alive} of ${now.count}`),
            h("button", { type: "button", class: "quiet icon-only small", title: tr("Remove"), "aria-label": tr`Remove ${visit.name || id}`, onclick: event => {
                event.preventDefault();
                delete draft.area.json.beasts[id];
                if (Object.keys(draft.area.json.beasts).length === 0) delete draft.area.json.beasts;
                tools.changed();
                tools.redraw();
            } }, icon("trash"))),
        h("div", { class: "inside" },
            h("code", { class: "muted" }, id),
            objectForm(typed("BeastVisit"), visit, { catalog, changed: tools.changed }, { only: FIELDS }),
            about && h("div", { class: "hint" }, about),
            talkPart(id, tools),
            h("div", { class: "row" }, h("button", { type: "button", onclick: async () => {
                if (await tools.save()) await attempt(() => post("areas/beasts", { id }), tr("They have come."));
            } }, tr("Bring them now")), now && h("span", { class: "muted" }, tr`They leave in ${now.minutes} min.`))));
}
