// The view "Map": who is where, live.
import { get, post } from "../api.js";
import { attempt, dialog, facts, field, fill, h, options } from "../dom.js";
import { live, onLive } from "../live.js";
import { WorldMap, npcMarker, playerMarker } from "../map/worldMap.js";
import { pickPlace } from "../map/pick.js";
import { loadCatalog, thingName } from "../npc/catalog.js";
import { mainThing } from "../npc/stepWords.js";
import { matches } from "../words.js";
import { banPlayer, kickPlayer } from "./playerActions.js";

function open(host, [wanted]) {
    let chosen = null;
    let catalog = null;
    let query = "";
    let community = "";
    let cardFor = null;
    const search = h("input", { type: "search", placeholder: tr("Search a name or a profession"), "aria-label": tr("Search"), oninput: () => { query = search.value; refresh(); } });
    const filter = h("select", { "aria-label": tr("Group"), onchange: () => { community = filter.value; refresh(); } }, h("option", { value: "" }, tr("All groups")));
    const list = h("ul", { class: "list" });
    const mapHost = h("div");
    const card = h("section", { class: "map-card", hidden: true });
    fill(host, h("div", { class: "split map" },
        h("aside", { class: "side" },
            h("div", { class: "side-head" }, search, filter,
                h("div", { class: "row" },
                    h("button", { onclick: createNpc }, tr("New character")),
                    h("button", { onclick: changeTime }, tr("Time of day")),
                    h("button", { onclick: announce }, tr("Announcement")))),
            list),
        h("div", { class: "content" }, mapHost)));
    const map = new WorldMap(mapHost, { click: (_, marker) => choose(marker?.id ?? null) });
    mapHost.append(card);

    loadCatalog().then(loaded => {
        catalog = loaded;
        filter.append(...options(Object.entries(loaded.communities), community));
        refresh();
    }, () => {});

    const isShown = npc => (!community || catalog?.factions.find(faction => faction.id === npc.faction)?.community === community) && (!query || matches(query, npc.name, npc.label));

    function refresh() {
        const state = live.state;
        if (!state) return;
        const people = state.players.filter(player => !query || matches(query, player.name));
        const shown = state.npcs.filter(isShown);
        map.setMarkers([...shown.map(npcMarker), ...people.map(playerMarker)]);
        drawList(people, shown);
        if (chosen) drawCard();
    }

    function drawList(people, shown) {
        const scroll = list.scrollTop;
        const focused = document.activeElement?.dataset?.id;
        const item = (marker, name, sub, side) => h("li", {}, h("button", { "data-id": marker.id, "aria-current": marker.id === chosen ? "true" : null, onclick: () => choose(marker.id, true) },
            h("span", { class: "dot" + (marker.isDead ? " dead" : ""), style: { background: marker.color ?? "#ff8a3c" } }),
            h("span", { class: "name" }, name), h("span", { class: "muted" }, side), h("span", { class: "sub" }, sub)));
        fill(list,
            people.map(player => item(playerMarker(player), player.name, tr("player"), `${player.ping} ms`)),
            [...shown].sort((a, b) => a.name.localeCompare(b.name, document.documentElement.lang)).map(npc => item(npcMarker(npc), npc.name, npc.label, npc.isAlive ? "" : npc.isFallen ? tr("dead") : tr("is coming back"))));
        list.scrollTop = scroll;
        if (focused) list.querySelector(`[data-id="${CSS.escape(focused)}"]`)?.focus({ preventScroll: true });
    }

    function choose(id, moves = false) {
        chosen = id;
        map.selected = id;
        map.stops = [];
        map.followed = null;
        const marker = map.markers.get(id);
        if (marker && moves) map.goTo(marker.x, marker.z);
        cardFor = null;
        card.hidden = !marker;
        refresh();
        list.querySelector("[aria-current]")?.scrollIntoView({ block: "nearest" });
        if (marker?.npc) showDay(id, marker.npc.key);
    }

    async function showDay(id, key) {
        const npc = await get("npc", { key }).catch(() => null);
        if (chosen !== id || !npc) return;
        const day = (npc.isOwn ? npc.file?.json.day : npc.resident?.day) ?? [];
        map.stops = day.map(task => ({ x: task.x, z: task.z, text: `${task.from}–${task.to} ${thingName(mainThing(task))}` }));
    }

    // Buttons stay the same elements between refreshes, so a click never lands on a replaced one.
    let details = null;
    function drawCard() {
        const marker = map.markers.get(chosen);
        if (!marker) {
            card.hidden = true;
            return;
        }
        if (cardFor !== chosen) {
            cardFor = chosen;
            details = h("div");
            const follow = h("button", { onclick: () => { map.followed = map.followed ? null : chosen; } }, tr("Follow / let go"));
            fill(card,
                h("header", {}, h("h2", {}, marker.name), h("button", { class: "quiet", "aria-label": tr("Close"), onclick: () => choose(null) }, "✕")),
                details,
                h("div", { class: "row" }, marker.player ? playerButtons(marker.player) : npcButtons(marker.npc), follow));
        }
        const thing = marker.npc ?? marker.player;
        fill(details, facts([
            [tr("Role"), thing.label],
            [tr("Occupation"), marker.npc && (thing.isAlive ? thingName(thing.activity) || tr("no occupation") : thing.isFallen ? tr("killed for good") : tr("dead, back in a moment"))],
            [tr("Health"), `${thing.health} / ${thing.maxHealth}`],
            [tr("Place"), `${thing.x}, ${thing.y}, ${thing.z}`],
            [tr("Tree"), thing.tree],
        ]));
    }

    const act = (npc, body, text) => attempt(() => post("npc/act", { key: npc.key, ...body }), text);
    const npcButtons = npc => [
        h("button", { class: "primary", onclick: () => { location.hash = `#/characters/${encodeURIComponent(npc.key)}`; } }, tr("Edit")),
        h("button", { onclick: () => { location.hash = `#/trees/${npc.i}`; } }, tr("Tree")),
        npc.isFallen
            ? h("button", { onclick: () => act(npc, { act: "revive" }, tr`${npc.name} comes back.`) }, tr("Bring back"))
            : h("button", { onclick: async () => {
                const place = await pickPlace(tr`Where to move: ${npc.name}?`, npc);
                if (place) act(npc, { act: "move", ...place }, tr`${npc.name} stands in a new place, but the plan of the day will call them away soon.`);
            } }, tr("Move for a moment")),
        !npc.isFallen && h("button", { class: "danger", onclick: () => act(npc, { act: "kill" }, tr`${npc.name} dies and will come back.`) }, tr("Kill")),
    ];
    const playerButtons = player => [
        h("button", { class: "primary", onclick: () => { location.hash = `#/players/${player.id}`; } }, tr("Player's sheet")),
        h("button", { onclick: async () => {
            const place = await pickPlace(tr`Where to move: ${player.name}?`, player);
            if (place) attempt(() => post("player/act", { id: player.id, act: "teleport", ...place }), tr`${player.name} was moved.`);
        } }, tr("Move there")),
        h("button", { onclick: () => kickPlayer(player) }, tr("Kick out")),
        h("button", { class: "danger", onclick: () => banPlayer(player) }, tr("Ban")),
    ];

    async function createNpc() {
        const place = await pickPlace(tr("Where should the new character stand?"));
        if (!place) return;
        const values = await dialog(tr("New character"), [
            field(tr("First name"), h("input", { name: "name", required: true, maxlength: 28 })),
            field("Id", h("input", { name: "id", required: true, pattern: "[a-z0-9_\\-]+" }), tr("File name, as instances in the game: plain lower-case letters, digits and '_', e.g. bau_5002_john.")),
        ], { confirm: tr("Create") });
        if (values && await attempt(() => post("npc/create", { ...values, ...place }), tr`${values.name} will appear in a moment.`)) {
            setTimeout(() => { location.hash = `#/characters/${encodeURIComponent("npc:" + values.id)}`; }, 1500);
        }
    }

    async function changeTime() {
        const values = await dialog(tr("Time of day in the game"), field(tr("Hour"), h("input", { name: "time", type: "time", required: true, value: "08:00" })), { confirm: tr("Set") });
        if (values) attempt(() => post("time", values), tr`It is ${values.time} in the game.`);
    }

    async function announce() {
        const values = await dialog(tr("Announcement for all players"), field(tr("Content"), h("input", { name: "text", required: true, maxlength: 200 })), { confirm: tr("Send") });
        if (values) attempt(() => post("announce", values), tr("Sent."));
    }

    let isFirst = true;
    const stop = onLive(() => {
        refresh();
        if (isFirst && live.state) {
            isFirst = false;
            if (wanted) choose(wanted, true);
        }
    });
    return {
        close: () => { stop(); map.close(); },
        params: ([id]) => { if (id) choose(id, true); },
    };
}

export const world = { title: tr("Map"), open };
