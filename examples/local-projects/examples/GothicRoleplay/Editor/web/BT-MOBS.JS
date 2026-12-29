// The "Mobs" tab: animals and monsters placed with a ready fight scheme and a time of return. The server keeps them in
// life.json, "packs" (EditorService.Mobs). BT-EDITOR.JS gives the page tools and passes messages and clicks here.
(() => {
"use strict";

const WHAT = "mob";
// NPCB_PLACE_ANIMAL in npc/placing/state.nut
const ANIMAL = 3;
// The server gives the place of a group this high (cm).
const ABOVE_GROUND = 100;
const DEFAULTS = { scheme: "", name: "", count: 1, spread: 300, respawnMinutes: 30, health: 0, strength: 0 };
const NUMBERS = ["count", "spread", "respawnMinutes", "health", "strength"];
const byId = id => document.getElementById("mob-" + id);

window.BTE_MOBS = ({ el, send, game, placing, flyTo, ask, toast }) => {
    let kinds = [];
    let schemes = [];
    let groups = [];
    let edited = null;     // id of the group in the form; null: a new one
    let isCarried = false; // the group in the form goes with the cursor
    const rows = new Map();

    const kindOf = id => kinds.find(kind => kind.id === id);
    const nameOf = kind => `${kind.instance} (${kind.name})`;
    const schemeOf = id => schemes.find(scheme => scheme.id === id);

    // ------------------------------------------------ the form
    function fillChoices() {
        const kind = byId("who");
        const scheme = byId("scheme");
        const chosen = { who: kind.value, scheme: scheme.value };
        kind.replaceChildren(...kinds.map(item => new Option(nameOf(item), item.id)));
        scheme.replaceChildren(new Option("", ""), ...schemes.map(item => new Option(item.name, item.id)));
        if (kindOf(chosen.who)) kind.value = chosen.who;
        if (schemeOf(chosen.scheme)) scheme.value = chosen.scheme;
        describeKind();
    }

    function describeKind() {
        const kind = kindOf(byId("who").value);
        if (!kind) return;
        byId("scheme").options[0].textContent = tr("Its own: ") + kind.scheme;
        byId("health").placeholder = kind.health;
        byId("strength").placeholder = kind.strength;
        byId("name").placeholder = kind.name;
        byId("about").textContent = schemeOf(byId("scheme").value)?.about ?? "";
        byId("spread").disabled = Number(byId("count").value) < 2;
        if (placing.isOwner(owner)) placing.shape(look());
    }

    function show(values) {
        byId("scheme").value = values.scheme;
        byId("name").value = values.name;
        for (const field of NUMBERS) byId(field).value = values[field];
        // Empty shows the number of the kind instead.
        for (const field of ["health", "strength"]) if (!values[field]) byId(field).value = "";
        if (values.who && kindOf(values.who)) byId("who").value = values.who;
        describeKind();
    }

    function read() {
        const values = { who: byId("who").value, scheme: byId("scheme").value, name: byId("name").value.trim() };
        for (const field of NUMBERS) {
            const box = byId(field);
            const number = box.value.trim() === "" ? DEFAULTS[field] : Number(box.value.replace(",", "."));
            if (!Number.isFinite(number) || number < Number(box.min) || number > Number(box.max)) {
                toast(tr`${box.previousElementSibling.textContent}: from ${box.min} to ${box.max}.`, "err");
                box.focus();
                return null;
            }

            values[field] = field === "respawnMinutes" || field === "spread" ? number : Math.round(number);
        }

        return values;
    }

    function save(place) {
        const values = read();
        if (values) send("bte.mob.save", { ...values, ...(edited ? { id: edited } : {}), ...place });
    }

    function edit(group) {
        placing.stop();
        isCarried = false;
        edited = group?.id ?? null;
        byId("form-title").textContent = group ? tr("Group: ") + group.id : tr("New mobs");
        for (const element of document.querySelectorAll("[data-mob-mode]")) {
            element.classList.toggle("hidden", (element.dataset.mobMode === "edit") !== !!group);
        }

        if (group) show(group);
        else show({ ...DEFAULTS, ...pick(["count", "spread", "respawnMinutes"]) });
        draw();
        if (group) hold(group);
    }

    // A series of groups usually has the same settings, so a new one starts from the last ones.
    function pick(fields) {
        return Object.fromEntries(fields.filter(field => byId(field).value !== "").map(field => [field, Number(byId(field).value)]));
    }

    // ------------------------------------------------ placing
    const isPointing = () => placing.isOwner(owner) && placing.mode === "follow";
    const look = () => ({
        kind: ANIMAL,
        model: kindOf(byId("who").value)?.instance ?? "",
        count: Number(byId("count").value) || 1,
        spread: Number(byId("spread").value) || 0,
    });

    function hold(group) {
        placing.hold(owner, look(), "", { ...group, y: group.y - ABOVE_GROUND });
    }

    function showPoint() {
        const on = isPointing() && !edited;
        byId("point").textContent = on ? tr("Stop placing (Esc)") : tr("Place by clicking on the ground");
        byId("point").classList.toggle("on", on);
    }

    // In the game a click places one more and the preview stays; in the middle of the view there is no angle.
    const owner = {
        what: WHAT,
        placed(x, y, z, yaw) {
            save({ x, y, z, ...(Number.isFinite(yaw) ? { yaw } : {}) });
            if (!isCarried) return;
            isCarried = false;
            hold({ x, y, z, yaw });
        },
    };

    // ------------------------------------------------ the list
    function returnOf(group) {
        if (group.returnsIn === null) return "";
        const minutes = Math.ceil(group.returnsIn / 60);
        return group.returnsIn < 60 ? tr`returns in ${group.returnsIn} s` : tr`returns in ${minutes} min`;
    }

    function rowOf(group) {
        let row = rows.get(group.id);
        if (row) return row;
        row = el("div", "item");
        row.append(el("span", "dot"), el("span", "name"), el("span", "meta"), el("span", "sub"));
        row.addEventListener("click", () => {
            const now = groups.find(item => item.id === group.id);
            if (!now) return;
            edit(now);
            flyTo(now);
        });
        rows.set(group.id, row);
        return row;
    }

    function draw() {
        const list = byId("list");
        const query = byId("filter").value.trim().toLowerCase();
        const shown = groups
            .filter(group => !query || [group.id, group.title, kindOf(group.who)?.instance].join(" ").toLowerCase().includes(query))
            .sort((a, b) => a.d === null ? a.id.localeCompare(b.id) : a.d - b.d);
        const keep = new Set(shown.map(group => group.id));
        for (const [id, row] of rows) if (!keep.has(id)) { row.remove(); rows.delete(id); }
        shown.forEach((group, position) => {
            const row = rowOf(group);
            const [dot, name, meta, sub] = row.children;
            row.classList.toggle("selected", edited === group.id);
            row.classList.toggle("dead", group.alive === 0);
            dot.style.background = group.color;
            name.textContent = `${group.title} ×${group.count}`;
            meta.textContent = group.d === null ? "" : `${group.d} m`;
            sub.textContent = [tr`alive ${group.alive}`, returnOf(group)].filter(Boolean).join(", ");
            row.title = [group.id, schemeOf(group.scheme)?.name].filter(Boolean).join("\n");
            if (list.children[position] !== row) list.insertBefore(row, list.children[position] || null);
        });
        byId("none").classList.toggle("hidden", groups.length > 0);
    }

    // ------------------------------------------------ buttons
    byId("who").addEventListener("change", describeKind);
    byId("scheme").addEventListener("change", describeKind);
    byId("count").addEventListener("input", describeKind);
    byId("filter").addEventListener("input", draw);
    byId("point").addEventListener("click", () => { if (isPointing()) placing.stop(); else placing.start(owner, look()); });
    byId("carry").addEventListener("click", () => {
        placing.stop();
        isCarried = true;
        placing.start(owner, look(), "", groups.find(group => group.id === edited)?.yaw);
    });
    byId("middle").addEventListener("click", () => game("npcbCamPlace", WHAT));
    byId("move").addEventListener("click", () => game("npcbCamPlace", WHAT));
    byId("save").addEventListener("click", () => save({}));
    byId("raise").addEventListener("click", () => send("bte.mob.raise", { id: edited }));
    byId("new").addEventListener("click", () => edit(null));
    byId("remove").addEventListener("click", async () => {
        const id = edited;
        if (await ask(tr`Remove the group ${id} from the world for good?`, [tr("Remove"), tr("Cancel")]) !== tr("Remove")) return;
        send("bte.mob.remove", { id });
        edit(null);
    });
    show(DEFAULTS);

    return {
        ...owner,
        showPoint,
        escape() {
            const group = groups.find(item => item.id === edited);
            if (isCarried && group) { isCarried = false; hold(group); }
            else if (edited) edit(null);
            else placing.stop();
        },
        init(catalog) {
            kinds = catalog?.kinds ?? [];
            schemes = catalog?.schemes ?? [];
            fillChoices();
            draw();
        },
        update(list) {
            groups = list;
            if (edited && !groups.some(group => group.id === edited)) edit(null);
            draw();
        },
    };
};
})();
