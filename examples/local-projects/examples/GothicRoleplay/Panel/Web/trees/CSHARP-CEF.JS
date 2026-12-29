// Stands in for the CEF bridge: in the panel the tree editor talks to the server over HTTP and has a map instead of the game camera.
(() => {
    "use strict";

    const listeners = new Map();
    const client = crypto.randomUUID ? crypto.randomUUID() : String(Math.random()).slice(2);
    const outgoing = [];
    let isSending = false;
    let isConnected = false;
    let map = null;
    let heights = null;
    let npcs = [];
    let wanted = Number(decodeURIComponent(location.hash.slice(1))) || null;
    let wantsAny = location.hash.length > 1;

    async function call(path, body) {
        const response = await fetch(path, body === undefined ? {} : {
            method: "POST",
            headers: { "Content-Type": "application/json", "X-Requested-With": "panel" },
            body: JSON.stringify(body),
        });
        if (response.status === 401) parent.location.reload();
        if (!response.ok) throw new Error((await response.json().catch(() => ({}))).error || tr`Error ${response.status}`);
        return response.json();
    }

    // One request at a time, so parts of a big tree arrive in order.
    async function flush() {
        if (isSending) return;
        isSending = true;
        while (outgoing.length > 0) {
            const messages = outgoing.splice(0, 20);
            try { await call("/api/trees/send", { client, messages }); }
            catch (error) { emit("bte.result", { op: "send", ok: false, text: error.message }); }
        }
        isSending = false;
    }

    async function poll() {
        for (;;) {
            try {
                const { messages } = await call("/api/trees/poll?client=" + client);
                for (const { name, payload } of messages) emit(name, payload);
            } catch {
                await new Promise(resolve => setTimeout(resolve, 2000));
            }
        }
    }

    function emit(name, payload) {
        if (name === "bte.npcs") showNpcs(payload.list);
        for (const handler of listeners.get(name) ?? []) handler(payload);
    }

    function showNpcs(list) {
        npcs = list;
        map?.setMarkers(list.filter(npc => npc.id !== null).map(npc => ({ id: npc.id, x: npc.x, z: npc.z, color: npc.color, name: npc.name, kind: "npc", isDead: !npc.alive })));
        if (!wantsAny) return;
        wantsAny = false;
        openWanted();
    }

    // The page itself picks the character, exactly like after a click in the world.
    function openWanted() {
        const npc = npcs.find(item => item.i === wanted);
        if (npc?.id !== null && npc?.id !== undefined) setTimeout(() => window.bteScenePick(String(npc.id)), 0);
    }

    window.addEventListener("message", event => {
        if (event.origin !== location.origin || !event.data?.openNpc) return;
        wanted = event.data.openNpc;
        openWanted();
    });

    window.GothicOnlineCef = {
        on(name, handler) {
            if (!listeners.has(name)) listeners.set(name, new Set());
            listeners.get(name).add(handler);
        },
        connect() {
            if (!isConnected) poll();
            isConnected = true;
            return true;
        },
        send(name, payload) {
            outgoing.push({ name, payload });
            flush();
            return true;
        },
    };

    async function openMap() {
        const [{ WorldMap }, module] = await Promise.all([import("/js/map/worldMap.js"), import("/js/map/heights.js")]);
        heights = module;
        const style = document.createElement("link");
        style.rel = "stylesheet";
        style.href = "/css/map.css";
        document.head.append(style);
        map = new WorldMap(document.getElementById("scene"));
        // The editor's own handlers drive the map, so the canvas must not take the mouse.
        map.canvas.style.pointerEvents = "none";
        window.bteVisible(true);
    }

    const place = what => placeAt(what, map.width / 2 + map.shift.x, map.height / 2 + map.shift.y);

    async function placeAt(what, x, y) {
        const point = map.toWorld(x, y);
        const levels = await heights.levelsAt(point.x, point.z).catch(() => []);
        const level = heights.likelyLevel(levels, point.x, point.z, npcs);
        if (level === null) emit("bte.result", { op: "place", ok: false, text: tr("There is nothing to stand on in this place. Move the map.") });
        else window.bteScenePlace(what, [point.x, level, point.z].join(","));
    }

    const markerAt = (u, v) => map?.markerAt(u * innerWidth, v * innerHeight);
    const camera = {
        npcbEditorPageReady: openMap,
        npcbEditorHide: () => { parent.location.hash = "#/mapa"; },
        npcbCamLand: () => { parent.location.hash = "#/mapa"; },
        npcbCamFollow: (id, x, y, z) => {
            map.goTo(x, z);
            map.followed = map.selected = id;
            window.bteCamera(true);
        },
        npcbCamFree: () => { map.followed = null; window.bteCamera(false); },
        npcbCamPlace: place,
        npcbCamPlaceClick: (what, u, v) => placeAt(what, u * innerWidth, v * innerHeight),
        npcbCamPick: (u, v) => { const marker = markerAt(u, v); if (marker) window.bteScenePick(String(marker.id)); },
        npcbCamHover: (u, v) => window.bteHover(String(markerAt(u, v)?.id ?? -1)),
        npcbCamLook: (dx, dy) => {
            if (map.followed !== null) window.bteCamera(false);
            map.pan(dx, dy);
        },
        npcbCamZoom: step => map.zoom(step > 0 ? 1.25 : 0.8),
        npcbCamScene: (left, top, right, bottom) => {
            map.shift = { x: ((left + right) / 2 - 0.5) * innerWidth, y: ((top + bottom) / 2 - 0.5) * innerHeight };
        },
    };
    // The map shows no preview and no heights of objects, so building is done in the game.
    window.BTE_HAS_PREVIEW = false;
    document.addEventListener("DOMContentLoaded", () => document.body.classList.add("web"));
    window.squirrel = { call: (name, ...args) => camera[name]?.(...args) };
})();
