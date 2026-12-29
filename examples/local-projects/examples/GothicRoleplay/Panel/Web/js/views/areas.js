// The view "Areas": borders of farms and places inside them drawn on the map, and what one can do there.
import { AreaBook, groundAt, loadState } from "../areas/book.js";
import { AreaCanvas } from "../areas/canvas.js";
import { areaForm } from "../areas/form.js";
import { dialoguesAbout } from "../areas/talk.js";
import { crosses, middleOf, sizeOf } from "../areas/shape.js";
import { ID_PATTERN, codeFrom, freeCode, withoutPrefix } from "../content/ids.js";
import { inWords } from "../content/problems.js";
import { attempt, confirmed, dialog, field, fill, h, options } from "../dom.js";
import { unfinishedIn } from "../form/typedRows.js";
import { WorldMap } from "../map/worldMap.js";
import { loadCatalog, nameIn } from "../npc/catalog.js";
import { icon } from "../ui/icons.js";
import { matches } from "../words.js";

const STATE_PERIOD = 3000;

function open(host, params) {
    const book = new AreaBook();
    let catalog = null;
    let draft = null;
    let state = {};
    let isClosed = false;
    let shapeChanged = () => {};
    const openVisits = new Set();

    const search = h("input", { type: "search", placeholder: tr("Search"), "aria-label": tr("Search"), oninput: drawList });
    const list = h("ul", { class: "list" });
    const start = h("button", { type: "button", class: "primary", onclick: () => startDrawing() }, icon("add"), tr("Draw a new area"));
    const mapHost = h("div");
    const banner = h("div", { class: "map-banner", hidden: true });
    const side = h("aside", { class: "area-side" });
    fill(host, h("div", { class: "split areas" }, h("aside", { class: "side" }, h("div", { class: "side-head" }, start, search), list), h("div", { class: "content" }, mapHost), side));
    const map = new WorldMap(mapHost);
    mapHost.append(banner);

    const canvas = new AreaCanvas(map, {
        areas: () => paintedAreas(),
        circles: () => state.circles ?? [],
        chosen: () => draft,
        changed: () => { shapeChanged(); mark(); },
        choose: (x, z) => {
            const found = book.at(x, z);
            // A click on the chosen one goes to the land around it, so a border hidden under a field can be reached.
            if (found && found.id !== draft?.area.entry.id) go(found.id);
        },
        finish: points => finishDrawing(points),
        stopped: () => use(null),
    });

    // ------------------------------------------------ the list and the map
    const jsonOf = entry => entry.id === draft?.area.entry.id ? draft.area.json : entry.json;
    const colorOf = json => catalog?.factions.find(faction => faction.community === book.communityOf(json))?.color;
    let painted = [];
    function paintedAreas() {
        return painted;
    }

    function drawList() {
        painted = book.areas.map(entry => ({ id: entry.id, name: jsonOf(entry).name, shape: jsonOf(entry).shape, color: colorOf(jsonOf(entry)), isBorder: !jsonOf(entry).inside }))
            .sort((a, b) => sizeOf(b.shape) - sizeOf(a.shape));
        const rows = [];
        const visit = (parent, depth) => book.areas.filter(entry => (jsonOf(entry).inside ?? "") === parent)
            .sort((a, b) => jsonOf(a).name.localeCompare(jsonOf(b).name, document.documentElement.lang))
            .forEach(entry => { rows.push({ entry, depth }); visit(entry.id, depth + 1); });
        visit("", 0);
        const shown = rows.filter(({ entry }) => !search.value || matches(search.value, entry.id, jsonOf(entry).name));
        fill(list, shown.map(({ entry, depth }) => h("li", {}, h("button", { type: "button", style: { paddingLeft: 12 + depth * 18 + "px" }, "aria-current": entry.id === draft?.area.entry.id ? "true" : null, onclick: () => go(entry.id, true) },
            h("span", { class: "dot", style: { background: colorOf(jsonOf(entry)) ?? "#c8c8c8" } }), h("span", { class: "name" }, jsonOf(entry).name), h("span", { class: "muted" }, isInvaded(entry) ? tr("beasts!") : ""), h("span", { class: "sub" }, [entry.id, aboutOf(entry)].filter(text => text).join(", "))))),
        shown.length === 0 && h("li", { class: "muted", style: { padding: "12px" } }, book.areas.length === 0 ? tr("There is nothing here yet.") : tr("Nothing matches.")));
    }

    const isInvaded = entry => Object.keys(entry.json.beasts ?? {}).some(id => state.visits?.[id]?.alive > 0);
    function aboutOf(entry) {
        const crops = book.crops.filter(crop => crop.json.area === entry.id).map(crop => nameIn("items", crop.json.item));
        const beasts = Object.values(jsonOf(entry).beasts ?? {}).map(visit => visit.name);
        return [...crops, ...beasts].join(", ") || nameIn("communities", book.communityOf(jsonOf(entry))) || entry.id;
    }

    // ------------------------------------------------ choosing and the form
    const isDirty = () => draft !== null && book.isDirty(draft);

    function go(id, isShown = false) {
        const entry = isShown && book.find(id);
        if (entry) canvas.show(jsonOf(entry).shape);
        if (id === draft?.area.entry.id) return;
        location.hash = "#/areas" + (id ? "/" + encodeURIComponent(id) : "");
    }

    const save = h("button", { type: "button", class: "primary", onclick: () => store() }, tr("Save"));
    const undo = h("button", { type: "button", onclick: reset }, tr("Undo changes"));
    const status = h("span", { class: "muted" });
    const problem = h("p", { class: "error", role: "alert" });
    const savebar = h("div", { class: "savebar" }, save, undo, status, problem);

    function mark() {
        save.disabled = !isDirty();
        undo.disabled = !isDirty();
        status.textContent = isDirty() ? tr("Unsaved changes") : tr("Saved");
        problem.textContent = "";
        drawList();
    }

    function drawForm(openedVisit = null) {
        if (openedVisit) openVisits.add(openedVisit);
        if (!draft) {
            fill(side, h("div", { class: "area-form" }, h("h2", {}, tr("Areas")), h("p", { class: "muted" }, tr("Draw the border of a farm, and inside it for example fields. For every area you choose what grows there, what work can be done and which beasts come."),),
                h("p", { class: "muted" }, tr("Click an area on the map or on the list. The dashed circles are old borders of groups that nobody has drawn yet."))));
            return;
        }
        const shapes = [];
        shapeChanged = () => shapes.forEach(redraw => redraw());
        areaForm(side, {
            draft, book, catalog, savebar, save: store, remove, drawAgain,
            changed: mark, redraw: drawForm, onShape: redraw => shapes.push(redraw),
            show: () => canvas.show(draft.area.json.shape),
            put: use, isPutting: part => canvas.tool?.kind === "put" && canvas.tool.owner === part,
            state: () => state, isOpen: id => openVisits.has(id), keepOpen: (id, isOpen) => isOpen ? openVisits.add(id) : openVisits.delete(id),
        });
        mark();
    }

    function reset() {
        const { entry } = draft.area;
        use(null);
        if (entry.version === "") {
            book.areas = book.areas.filter(area => area !== entry);
            draft = null;
            go("");
        } else {
            draft = book.draftOf(entry);
        }
        drawList();
        drawForm();
    }

    async function store() {
        if (!isDirty()) return true;
        const unfinished = unfinishedIn(side);
        const text = unfinished ? tr("Complete or remove the row in which something is missing.") : crosses(draft.area.json.shape) ? tr("The outline crosses itself.") : draft.crops.some(crop => !(crop.json.points?.length > 0)) ? tr("A crop needs at least one plant.") : "";
        if (text) {
            problem.textContent = text;
            unfinished?.focus();
            return false;
        }
        use(null);
        save.disabled = true;
        const saving = draft;
        try {
            const result = await book.save(saving);
            await attempt(async () => result, tr("Saved. The game will load the changes in a moment."));
        } catch (error) {
            mark();
            problem.textContent = inWords(error.message);
            return false;
        }
        catalog = await loadCatalog(true).catch(() => catalog);
        if (isClosed || draft !== saving) return true;
        draft = book.draftOf(book.find(saving.area.entry.id));
        drawForm();
        return true;
    }

    async function remove() {
        const { entry } = draft.area;
        if (book.childrenOf(entry.id).length > 0) {
            await attempt(() => Promise.reject(new Error(tr("Other areas lie in it. Move or remove them first."))));
            return;
        }
        const talks = Object.keys(entry.json.beasts ?? {}).flatMap(id => dialoguesAbout(book, id)).map(dialogue => dialogue.id);
        if (talks.length > 0) {
            await attempt(() => Promise.reject(new Error(tr`Dialogues speak about its beasts. Remove them first: ${talks.join(", ")}`)));
            return;
        }
        if (entry.version !== "") {
            if (!await confirmed(tr`Remove '${entry.json.name}'?`, tr("Its plants stay in the world without the area. Its visits of beasts disappear."), tr("Remove"))) return;
            if (!await attempt(() => book.remove(entry), tr("Removed."))) return;
        } else {
            book.areas = book.areas.filter(area => area !== entry);
        }
        use(null);
        draft = null;
        drawList();
        drawForm();
        go("");
    }

    // ------------------------------------------------ tools on the map
    function use(tool) {
        const wasPutting = canvas.tool?.kind === "put";
        canvas.use(tool);
        banner.hidden = tool?.kind !== "draw";
        fill(banner, tr("Click corner after corner. Enter or a click on the first one closes the outline, Backspace takes one back, Esc gives up."));
        if (wasPutting && tool === null && draft) drawForm();
    }

    function startDrawing(isAgain = false) {
        if (!isAgain && isDirty() && !confirm(tr("Unsaved changes will be lost. Continue?"))) return;
        if (!isAgain && draft) {
            if (isDirty()) reset();
            draft = null;
            drawList();
            drawForm();
            go("");
        }
        use({ kind: "draw", points: [], isAgain });
    }

    const drawAgain = () => startDrawing(true);

    async function finishDrawing(points) {
        const { isAgain } = canvas.tool;
        if (crosses(points)) {
            await attempt(() => Promise.reject(new Error(tr("The outline crosses itself."))));
            return;
        }
        use(null);
        const middle = middleOf(points);
        const ground = await groundAt(middle.x, middle.z);
        if (isAgain) {
            if (!draft) return;
            Object.assign(draft.area.json, { shape: points, ground });
            drawForm();
            return;
        }
        const around = book.areas.filter(area => sizeOf(area.json.shape) > sizeOf(points)).length > 0 ? book.at(middle.x, middle.z) : null;
        const name = h("input", { name: "name", required: true, placeholder: tr("e.g. Field 1"), oninput: () => { id.value = freeCode(book.areas.map(area => area.id), codeFrom([withoutPrefix(book.communityOf({ inside: inside.value }) || community.value, "factions"), name.value].filter(Boolean).join("_"), "areas")); } });
        const id = h("input", { name: "id", required: true, pattern: ID_PATTERN });
        const inside = h("select", { name: "inside", onchange: () => { whose.hidden = inside.value !== ""; } }, options([["", tr("— (a border of its own)")], ...book.areas.map(area => [area.id, area.json.name])], around?.id ?? ""));
        const community = h("select", { name: "community" }, options([["", tr("nobody's")], ...Object.entries(catalog.communities)], ""));
        const whose = field(tr("Whose land"), community);
        whose.hidden = inside.value !== "";
        const values = await dialog(tr("New area"), [field(tr("Name"), name), field(tr("Lies in"), inside), whose, field("Id", id, tr("Other things refer to it and the database remembers it. Plain letters, digits and '_', as in the game: ITMI_, DIA_, MIS_."))], { confirm: tr("Next") });
        if (!values || isClosed) return;
        if (book.find(values.id.trim())) {
            await attempt(() => Promise.reject(new Error(tr`'${values.id.trim()}' already exists.`)));
            return;
        }
        const json = { name: values.name.trim(), ...values.inside ? { inside: values.inside } : values.community ? { community: values.community } : {}, ground, shape: points };
        book.areas.push({ path: "areas.json", id: values.id.trim(), json, version: "" });
        choose(values.id.trim());
        history.replaceState(null, "", "#/areas/" + encodeURIComponent(values.id.trim()));
    }

    // ------------------------------------------------ start
    function choose(id) {
        // Something drawn and never saved disappears with leaving it.
        if (draft?.area.entry.version === "" && draft.area.entry.id !== id) book.areas = book.areas.filter(area => area !== draft.area.entry);
        const entry = id && book.find(id);
        if (canvas.tool) use(null);
        draft = entry ? book.draftOf(entry) : null;
        side.scrollTop = 0;
        drawList();
        drawForm();
        return entry;
    }

    async function refreshState() {
        const next = await loadState().catch(() => null);
        if (isClosed || !next) return;
        const isOther = JSON.stringify(next.visits) !== JSON.stringify(state.visits);
        state = next;
        if (!isOther || !catalog) return;
        drawList();
        // Never while somebody types.
        if (draft && !side.contains(document.activeElement)) drawForm();
    }

    fill(side, h("p", { class: "page muted" }, tr("Loading...")));
    const ready = attempt(async () => {
        [catalog] = await Promise.all([loadCatalog(true), book.load(), refreshState()]);
    });
    ready.then(() => {
        if (isClosed || !catalog) return;
        const entry = choose(params[0]);
        const first = entry ?? book.areas[0];
        if (first) canvas.show(first.json.shape);
    });
    const timer = setInterval(refreshState, STATE_PERIOD);

    return {
        params: ([id]) => { if (catalog && (id ?? "") !== (draft?.area.entry.id ?? "")) choose(id); },
        isDirty,
        close: () => {
            isClosed = true;
            clearInterval(timer);
            canvas.close();
            map.close();
        },
    };
}

export const areas = { title: tr("Areas"), open };
