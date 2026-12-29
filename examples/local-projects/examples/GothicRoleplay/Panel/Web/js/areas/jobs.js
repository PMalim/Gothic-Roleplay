// "Other work here": work places from life.json (sawing, breaking rocks...) that stand in this area.
import { attempt, h } from "../dom.js";
import { openFlyout } from "../ui/flyout.js";
import { icon } from "../ui/icons.js";
import { onGround } from "./book.js";
import { contains } from "./shape.js";

const isHere = (draft, [x, , z]) => contains(draft.area.json.shape, x, z);

export function jobsSection(tools) {
    const { draft } = tools;
    const here = draft.jobs.map(job => ({ job, points: (job.json.points ?? []).filter(point => isHere(draft, point)) })).filter(({ points }) => points.length > 0);
    const putting = draft.jobs.find(tools.isPutting);
    const add = h("button", { type: "button", class: "small", onclick: () => openFlyout(add,
        draft.jobs.map(job => ({ id: job.entry.id, name: job.json.title, side: job.json.tool })),
        { placeholder: tr("What can be done here?"), choose: id => { tools.put(putter(draft.jobs.find(job => job.entry.id === id), tools)); tools.redraw(); } }) }, icon("add"), tr("Add a work place"));
    return h("section", { class: "block" },
        h("header", {}, h("h3", {}, tr("Other work here"))),
        h("div", { class: "hint" }, tr("Places used with the left Ctrl and a tool: sawing, breaking rocks and others.")),
        here.map(({ job, points }) => h("div", { class: "row" },
            h("span", { class: "grow" }, job.json.title, h("span", { class: "muted" }, " ×" + points.length)),
            h("a", { href: "#/life/jobs/" + encodeURIComponent(job.entry.id) }, tr("Settings")),
            h("button", { type: "button", class: "quiet icon-only small", title: tr("Remove from this area"), "aria-label": tr`Remove ${job.json.title}`, disabled: points.length === job.json.points.length, onclick: () => {
                job.json.points = job.json.points.filter(point => !isHere(draft, point));
                tools.changed();
                tools.redraw();
            } }, icon("trash")))),
        putting
            ? h("div", { class: "row" }, h("span", { class: "grow" }, tr`Click the place on the map: ${putting.json.title}`), h("button", { type: "button", class: "primary small", onclick: () => { tools.put(null); tools.redraw(); } }, tr("Finish (Esc)")))
            : h("div", { class: "row" }, add, h("a", { href: "#/life/jobs" }, tr("New kind of work"))));
}

function putter(job, tools) {
    const settle = async (index, x, z) => {
        const found = await attempt(() => onGround([[x, z]], tools.draft.area.json.ground ?? 0));
        if (!found) return;
        if (found.length === 1) job.json.points.splice(index, index < job.json.points.length ? 1 : 0, found[0]);
        else await attempt(() => Promise.reject(new Error(tr("There is nothing to stand on here."))));
        tools.changed();
        tools.redraw();
    };
    return {
        kind: "put",
        owner: job,
        points: () => job.json.points,
        add: (x, z) => settle(job.json.points.length, x, z),
        move: settle,
        remove: index => {
            if (job.json.points.length > 1) job.json.points.splice(index, 1);
            tools.changed();
            tools.redraw();
        },
    };
}
