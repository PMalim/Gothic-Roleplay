// The "World" tab: objects, mobs that can be used and effects. The server keeps them in built.json (EditorService.Building).
// The catalogue is made from the game by tools/world-catalog/build.js and read when the tab is opened for the first time.
(() => {
"use strict";

const WHAT = "build";
const KINDS = ["Thing", "Mob", "Effect"];
const PAGE = 120;
const byId = id => document.getElementById("build-" + id);
const NEW = { yaw: 0, pitch: 0, roll: 0, scale: 1, isSolid: true };
const NUMBERS = ["yaw", "pitch", "roll", "scale"];

window.BTE_BUILD = ({ el, send, placing, flyTo, ask, toast }) => {
    let catalog = null;      // kind -> [{ title, items: [{ model, name, picture, size }] }]
    let kind = "Thing";
    let chosen = null;       // the model to place
    let edited = null;       // id of the held object
    let isCarried = false;
    let shown = PAGE;
    let things = [];
    const rows = new Map();

    const thingOf = id => things.find(thing => thing.id === id);

    // ------------------------------------------------ the catalogue
    function load() {
        if (catalog) return;
        catalog = { Thing: [], Mob: [], Effect: [] };
        const script = document.createElement("script");
        script.src = "BT-CATALOG.JS";
        script.onload = () => { read(window.BTE_CATALOG); chooseKind(kind); };
        script.onerror = () => toast(tr("BT-CATALOG.JS is missing (tools/world-catalog/build.js)."), "err");
        document.head.append(script);
    }

    function read({ things, mobs, effects }) {
        const spot = (file, columns, rows, column, row) => ({
            backgroundImage: `url(${file})`,
            backgroundSize: `${columns * 100}% ${rows * 100}%`,
            backgroundPosition: `${column / (columns - 1) * 100}% ${rows > 1 ? row / (rows - 1) * 100 : 0}%`,
        });
        catalog.Thing = things.groups.map(group => ({
            title: group.title,
            items: group.items.map(([name, sheet, column, row, ...size]) => ({
                model: name + ".3DS",
                picture: spot(`BT-THINGS${String(sheet).padStart(2, "0")}.JPG`, things.columns, things.columns, column, row),
                size,
            })),
        }));
        catalog.Mob = mobs.groups.map(group => ({
            title: group.title,
            items: group.items.map(([model, name, index]) => ({
                model,
                name,
                picture: spot("BT-MOBS.PNG", mobs.columns, mobs.rows, index % mobs.columns, Math.floor(index / mobs.columns)),
            })),
        }));
        catalog.Effect = effects.map(group => ({
            title: group.title,
            items: group.items.map(({ name, color }) => ({ model: name, color })),
        }));
    }

    function chooseKind(next) {
        kind = next;
        for (const button of document.querySelectorAll("[data-build-kind]")) button.classList.toggle("on", button.dataset.buildKind === kind);
        const group = byId("group");
        group.replaceChildren(new Option(tr("All groups"), ""), ...(catalog?.[kind] ?? []).map(item => new Option(`${tr(item.title)} (${item.items.length})`, item.title)));
        shown = PAGE;
        drawCatalog();
    }

    function drawCatalog() {
        const title = byId("group").value;
        const words = byId("search").value.trim().toLowerCase().split(/\s+/).filter(Boolean);
        const items = (catalog?.[kind] ?? [])
            .filter(group => !title || group.title === title)
            .flatMap(group => group.items.map(item => ({ item, text: `${item.model} ${tr(group.title)}`.toLowerCase() })))
            .filter(({ text }) => words.every(word => text.includes(word)))
            .map(({ item }) => item);
        const grid = byId("grid");
        grid.classList.toggle("effects", kind === "Effect");
        grid.replaceChildren(...items.slice(0, shown).map(tileOf));
        byId("found").textContent = tr`${items.length} found`;
        grid.dataset.more = items.length > shown ? "1" : "";
    }

    function tileOf(item) {
        const tile = el("button", "tile" + (chosen?.model === item.model ? " selected" : ""));
        const picture = el("i");
        if (item.picture) Object.assign(picture.style, item.picture);
        else picture.style.background = colorOf(item.color);
        const size = item.size ? "\n" + item.size.join(" × ") + " cm" : "";
        tile.title = item.model + size;
        tile.append(picture, el("span", "", item.model.replace(/\.\w+$/, "")));
        tile.addEventListener("click", () => choose(item));
        return tile;
    }

    // Colours of particles are often dark, because the game adds them together.
    function colorOf(color) {
        if (color?.length !== 3 || color.some(part => !Number.isFinite(part))) return "#777";
        const strongest = Math.max(...color, 1);
        return `rgb(${color.map(part => Math.round(part / strongest * 230)).join()})`;
    }

    function choose(item) {
        placing.stop();
        edited = null;
        isCarried = false;
        chosen = { kind, model: item.model, name: item.name ?? "" };
        showForm({ ...NEW, isSolid: kind !== "Effect" });
        placing.start(owner, lookOf({ ...chosen, ...values() }));
        drawCatalog();
        drawList();
    }

    // ------------------------------------------------ the form
    const lookOf = thing => ({ kind: KINDS.indexOf(thing.kind), model: thing.model, pitch: thing.pitch, roll: thing.roll, scale: thing.scale });

    function values() {
        const read = Object.fromEntries(NUMBERS.map(field => {
            const box = byId(field);
            const number = Number(box.value.replace(",", "."));
            const isRight = box.value.trim() !== "" && Number.isFinite(number) && number >= Number(box.min) && number <= Number(box.max);
            return [field, isRight ? number : NEW[field]];
        }));
        return { ...read, isSolid: byId("isSolid").checked };
    }

    function showForm(thing) {
        for (const field of NUMBERS) byId(field).value = Math.round((thing[field] ?? NEW[field]) * 100) / 100;
        byId("isSolid").checked = thing.isSolid;
        byId("isSolid").disabled = (thing.kind ?? kind) === "Effect";
        byId("title").textContent = edited ? tr("Object: ") + edited : chosen ? chosen.model : tr("Choose an object");
        for (const element of document.querySelectorAll("[data-build-mode]")) {
            element.classList.toggle("hidden", (element.dataset.buildMode === "edit") !== !!edited);
        }
    }

    function changeForm(event) {
        const thing = edited ? thingOf(edited) : chosen;
        if (!thing) return;
        const now = { ...thing, ...values() };
        if (!edited) {
            if (event.target.id === "build-yaw") placing.start(owner, lookOf(now), "", (now.yaw + 360) % 360);
            else placing.shape(lookOf(now));
            return;
        }

        if (event.type !== "change") return;
        save(now);
        hold(now);
    }

    function save(thing) {
        const { id, kind, model, name, x, y, z, yaw, pitch, roll, scale, isSolid } = thing;
        send("bte.build.save", { ...(id ? { id } : {}), kind, model, name, x, y, z, yaw, pitch, roll, scale, isSolid });
        // The answer needs a moment, and the next change must start from this one.
        if (id) things = things.map(other => other.id === id ? { ...other, ...thing } : other);
    }

    // ------------------------------------------------ objects that stand
    function hold(thing) {
        placing.hold(owner, lookOf(thing), thing.id, thing);
    }

    function edit(id) {
        const thing = thingOf(id);
        placing.stop();
        edited = thing ? id : null;
        chosen = null;
        isCarried = false;
        showForm(thing ?? NEW);
        drawCatalog();
        drawList();
        if (thing) hold(thing);
    }

    const owner = {
        what: WHAT,
        placed(x, y, z, yaw) {
            if (!edited) {
                if (!chosen) return;
                save({ ...chosen, ...values(), x, y, z, yaw });
                byId("yaw").value = yaw;
                return;
            }

            const thing = { ...thingOf(edited), x, y, z, yaw };
            save(thing);
            byId("yaw").value = yaw;
            if (isCarried) {
                isCarried = false;
                hold(thing);
            }
        },
    };

    function drawList() {
        const list = byId("list");
        const query = byId("filter").value.trim().toLowerCase();
        const visible = things.filter(thing => thing.id.includes(query)).sort((a, b) => a.id.localeCompare(b.id, undefined, { numeric: true }));
        const keep = new Set(visible.map(thing => thing.id));
        for (const [id, row] of rows) if (!keep.has(id)) { row.remove(); rows.delete(id); }
        visible.forEach((thing, position) => {
            let row = rows.get(thing.id);
            if (!row) {
                row = el("div", "item");
                row.append(el("span", "dot"), el("span", "name", thing.id), el("span", "meta"));
                row.children[0].style.background = { Thing: "#8c8c8c", Mob: "#4d9de0", Effect: "#e8b83a" }[thing.kind];
                row.title = thing.model;
                row.addEventListener("click", () => { edit(thing.id); flyTo(thingOf(thing.id)); });
                rows.set(thing.id, row);
            }

            row.children[2].textContent = { Thing: tr("object"), Mob: tr("mob"), Effect: tr("effect") }[thing.kind];
            row.classList.toggle("selected", edited === thing.id);
            if (list.children[position] !== row) list.insertBefore(row, list.children[position] || null);
        });
        byId("none").classList.toggle("hidden", things.length > 0);
        byId("placed-tab").textContent = `${tr("Placed")} (${things.length})`;
    }

    function showPart(part) {
        for (const button of document.querySelectorAll("[data-build-part]")) button.classList.toggle("on", button.dataset.buildPart === part);
        byId("catalog").classList.toggle("hidden", part !== "catalog");
        byId("placed").classList.toggle("hidden", part !== "placed");
    }

    async function remove() {
        const id = edited;
        if (!id || await ask(tr`Remove ${id} from the world for good?`, [tr("Remove"), tr("Cancel")]) !== tr("Remove")) return;
        edit(null);
        send("bte.build.remove", { id });
    }

    function carry() {
        const thing = thingOf(edited);
        if (!thing) return;
        placing.stop();
        isCarried = true;
        placing.start(owner, lookOf(thing), thing.id, thing.yaw);
    }

    function copy() {
        const thing = thingOf(edited);
        if (!thing) return;
        placing.stop();
        edited = null;
        chosen = { kind: thing.kind, model: thing.model, name: thing.name };
        showForm(thing);
        placing.start(owner, lookOf(thing), "", thing.yaw);
        drawList();
    }

    // ------------------------------------------------ buttons
    for (const button of document.querySelectorAll("[data-build-kind]")) button.addEventListener("click", () => chooseKind(button.dataset.buildKind));
    for (const button of document.querySelectorAll("[data-build-part]")) button.addEventListener("click", () => showPart(button.dataset.buildPart));
    byId("group").addEventListener("change", () => { shown = PAGE; drawCatalog(); });
    byId("search").addEventListener("input", () => { shown = PAGE; drawCatalog(); });
    byId("filter").addEventListener("input", drawList);
    byId("grid").addEventListener("scroll", event => {
        const { scrollTop, scrollHeight, clientHeight, dataset } = event.target;
        if (!dataset.more || scrollTop + clientHeight < scrollHeight - 200) return;
        shown += PAGE;
        drawCatalog();
        event.target.scrollTop = scrollTop;
    });
    for (const field of [...NUMBERS, "isSolid"]) {
        byId(field).addEventListener("input", changeForm);
        byId(field).addEventListener("change", changeForm);
    }
    byId("move").addEventListener("click", carry);
    byId("copy").addEventListener("click", copy);
    byId("remove").addEventListener("click", remove);
    byId("done").addEventListener("click", () => edit(null));
    showForm(NEW);

    return {
        owner,
        open: load,
        // Esc: first the carried object goes back, then nothing is chosen.
        escape() {
            if (isCarried) edit(edited);
            else edit(null);
        },
        key(event) {
            if (event.key !== "Delete" || !edited) return false;
            remove();
            return true;
        },
        pick(id) {
            if (id) showPart("placed");
            edit(id || null);
        },
        update(list) {
            things = list;
            if (edited && !thingOf(edited)) edit(null);
            drawList();
        },
    };
};
})();
