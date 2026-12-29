// The editor of NPC behaviour trees (the CEF page cef://bt-editor.html in the game, F4). Server:
// examples/GothicRoleplay/Editor/EditorService.cs.
// Outside the game (without window.squirrel) the page works on data from dev/mock-data.js (made by
// tests/GothicRoleplay.Checks).
(() => {
"use strict";

const $ = selector => document.querySelector(selector);
function el(tag, className, text) {
    const node = document.createElement(tag);
    if (className) node.className = className;
    if (text !== undefined && text !== null) node.textContent = text;
    return node;
}
const L = window.BTE_LABELS;
function clamp(value, min, max) { return Math.max(min, Math.min(max, value)); }

// ---------------------------------------------------------------- transport
// Every event is JSON through the C# CEF bridge (CSHARP-CEF.JS). One CEF event carries at most 16 KiB of ASCII JSON, so big
// payloads (trees) go as "bte.part" pieces that the server glues back together; the server does the same the other way.
const SERVER_EVENTS = ["bte.init", "bte.npcs", "bte.mobs", "bte.built", "bte.npc", "bte.doc", "bte.live", "bte.result", "bte.reloaded"];
const BIG_EVENTS = new Set(["bte.apply", "bte.check", "bte.save"]);
const PART_BUDGET = 14000;
const handlers = {};
const incomingParts = new Map();
let transport = null;
let partSequence = 1;

function on(name, handler) { handlers[name] = handler; }
function dispatch(name, payload) {
    const handler = handlers[name];
    if (!handler) return;
    try { handler(payload); } catch (error) { console.error("[bte] " + name, error); }
}
function receivePart(part) {
    if (!part || typeof part.d !== "string") return;
    let entry = incomingParts.get(part.s);
    if (!entry) incomingParts.set(part.s, entry = { name: part.name, data: new Array(part.n), count: 0 });
    if (entry.data[part.i] !== undefined) return;
    entry.data[part.i] = part.d;
    if (++entry.count < part.n) return;
    incomingParts.delete(part.s);
    try { dispatch(entry.name, JSON.parse(entry.data.join(""))); } catch (error) { console.error("[bte] part", error); }
}
// Length of one character after JSON.stringify of the envelope and the bridge's \uXXXX escaping.
function cost(code) { return code === 34 || code === 92 ? 2 : code < 32 || code > 126 ? 6 : 1; }
function send(name, payload = {}) {
    if (!transport) return;
    const text = JSON.stringify(payload);
    let total = 0;
    for (let i = 0; i < text.length; i++) total += cost(text.charCodeAt(i));
    if (!BIG_EVENTS.has(name) && total <= PART_BUDGET) { transport.send(name, payload); return; }
    const parts = [];
    let start = 0, used = 0;
    for (let i = 0; i < text.length; i++) {
        const code = text.charCodeAt(i), c = cost(code);
        if (used + c > PART_BUDGET && i > start && !(code >= 0xDC00 && code <= 0xDFFF)) { parts.push(text.slice(start, i)); start = i; used = 0; }
        used += c;
    }
    parts.push(text.slice(start));
    const s = partSequence++;
    parts.forEach((d, i) => transport.send("bte.part", { s, i, n: parts.length, name, d }));
}

// ---------------------------------------------------------------- state
let catalog = null;
const types = new Map();
let npcs = [];
let npc = null;            // selected NPC (details from the server)
let live = null;           // last live frame of the selected NPC
let doc = null;            // { kind, key, title, file, custom, nodes: Map, start: {x, y}, dirty }
const view = { x: 120, y: 120, z: 1 };
let selected = new Set();
let selectedWire = null;   // id of the child whose parent wire is selected
let errorNode = null;
let undoStack = [], redoStack = [];
let clipboard = null;
let idSequence = 1;
let visible = false;
const sizes = new Map();   // node id -> { w, h } measured from the DOM
const dom = new Map();     // node id -> element
let mouse = { x: 0, y: 0 };
let reading = true;         // the overview (cards with unfolded branches) instead of editing nodes

const SUGGEST = { target: "target", key: "key", anim: "anim", anims: "anim", tree: "tree", need: "need", placeKind: "placeKind", placeId: "placeId" };
const COMPLEX = new Set(["lines", "anims", "with", "considerations", "json", "numbers"]);
const CATEGORY = [
    ["0.", "cat-use"], ["1.", "cat-flow"], ["2.", "cat-dec"], ["3.", "cat-util"], ["4.", "cat-data"],
    ["5.", "cat-move"], ["6.", "cat-act"], ["7.", "cat-fight"], ["8.", "cat-world"],
];
function categoryOf(type) {
    const found = CATEGORY.find(([prefix]) => (type.category || "").startsWith(prefix));
    return { cls: found ? found[1] : "cat-flow" };
}
function typeOf(node) {
    return types.get(node.type) || { name: node.type, category: "?", arity: "many", params: [], description: tr("Unknown node type (the server will report an error).") };
}
function canParent(node) { return node.id === "start" || typeOf(node).arity !== "leaf"; }

// ---------------------------------------------------------------- values of fields
function display(kind, value) {
    if (value === undefined || value === null) return "";
    switch (kind) {
        case "range": return Array.isArray(value) ? `${value[0]}-${value[1]}` : String(value);
        case "lines": case "anims": return Array.isArray(value) ? value.join("\n") : String(value);
        case "numbers": return Array.isArray(value) ? value.join(", ") : String(value);
        case "with":
            if (typeof value === "object" && !Array.isArray(value))
                return Object.entries(value).map(([k, v]) => `${k} = ${typeof v === "string" ? v : JSON.stringify(v)}`).join("\n");
            return JSON.stringify(value);
        case "considerations":
            return (Array.isArray(value) ? value : [value]).map(item => typeof item === "string" ? item
                : [item.source, item.curve, ...Object.entries(item).filter(([k]) => k !== "source" && k !== "curve").map(([k, v]) => `${k}=${v}`)]
                    .filter(part => part !== undefined && part !== "").join(" ")).join("\n");
        case "json": return typeof value === "string" ? value : JSON.stringify(value);
        default: return typeof value === "string" ? value : JSON.stringify(value);
    }
}
function loose(text) {
    if (text === "true") return true;
    if (text === "false") return false;
    if (/^-?\d+(\.\d+)?$/.test(text)) return Number(text);
    if (/^[\[{]/.test(text)) { try { return JSON.parse(text); } catch { /* text */ } }
    return text;
}
function parse(kind, text) {
    const s = (text || "").trim();
    if (s === "") return undefined;
    if (/^\$[\w.]+$/.test(s)) return s;   // $parameter of the character / subtree
    switch (kind) {
        case "number": case "int": { const n = Number(s.replace(",", ".")); return Number.isFinite(n) ? n : s; }
        case "bool": return s === "true" ? true : s === "false" ? false : s;
        case "range": {
            const m = s.match(/^(-?\d+(?:[.,]\d+)?)\s*(?:-|,|\.\.|–)\s*(-?\d+(?:[.,]\d+)?)$/);
            if (m) return [Number(m[1].replace(",", ".")), Number(m[2].replace(",", "."))];
            const n = Number(s.replace(",", "."));
            return Number.isFinite(n) ? n : s;
        }
        case "lines": case "anims": {
            const lines = s.split(/\r?\n/).map(line => line.trim()).filter(Boolean);
            return lines.length === 1 ? lines[0] : lines;
        }
        case "numbers": return s.split(/[,;\s]+/).filter(Boolean).map(part => Number(part.replace(",", ".")));
        case "with": {
            const result = {};
            for (const line of s.split(/\r?\n/)) {
                const m = line.match(/^\s*([^=\s]+)\s*=\s*(.*)$/);
                if (m) result[m[1]] = loose(m[2].trim());
            }
            return result;
        }
        case "considerations":
            return s.split(/\r?\n/).map(line => line.trim()).filter(Boolean).map(line => {
                const [source, ...rest] = line.split(/\s+/);
                if (!rest.length) return source;
                const item = { source };
                for (const part of rest) {
                    const kv = part.split("=");
                    if (kv.length === 2) item[kv[0]] = loose(kv[1]);
                    else item.curve = part;
                }
                return item;
            });
        case "json": try { return JSON.parse(s); } catch { return s; }
        case "value": return loose(s);
        default: return s;
    }
}
function isBinding(value) { return typeof value === "string" && value.startsWith("$"); }

// ---------------------------------------------------------------- document model
function newId() {
    let id;
    do id = "e" + (idSequence++).toString(36); while (doc && doc.nodes.has(id));
    return id;
}
function childrenOf(id) {
    const list = [];
    for (const node of doc.nodes.values()) if (node.parent === id) list.push(node);
    list.sort((a, b) => a.y - b.y || a.x - b.x);
    return list;
}
function rootNode() { return childrenOf("start")[0] || null; }
function connectedSet() {
    const set = new Set();
    const visit = id => { for (const child of childrenOf(id)) { set.add(child.id); visit(child.id); } };
    visit("start");
    return set;
}
function isAncestor(ancestorId, id) {
    for (let current = doc.nodes.get(id); current; current = doc.nodes.get(current.parent)) if (current.id === ancestorId) return true;
    return false;
}
function descendants(id) {
    const list = [];
    const visit = parent => { for (const child of childrenOf(parent)) { list.push(child.id); visit(child.id); } };
    visit(id);
    return list;
}
function flatten(json, parent, into) {
    const id = typeof json.id === "string" && json.id && !into.has(json.id) ? json.id : "x" + (into.size + 1);
    into.set(id, {
        id, type: json.type, name: json.name || "", args: { ...(json.args || {}) }, parent,
        x: typeof json.x === "number" ? json.x : NaN, y: typeof json.y === "number" ? json.y : NaN, order: into.size,
    });
    for (const child of json.children || []) flatten(child, id, into);
    return into;
}
function serialize(node) {
    const args = {};
    for (const [key, value] of Object.entries(node.args)) if (value !== undefined) args[key] = value;
    return {
        id: node.id, type: node.type, name: node.name || undefined, args,
        children: childrenOf(node.id).map(serialize), x: Math.round(node.x), y: Math.round(node.y),
    };
}
function snapshot() {
    return JSON.stringify({ nodes: [...doc.nodes.values()], start: doc.start });
}
function restore(text) {
    const state = JSON.parse(text);
    doc.nodes = new Map(state.nodes.map(node => [node.id, node]));
    doc.start = state.start;
    selected = new Set([...selected].filter(id => doc.nodes.has(id)));
    renderAll();
    renderInspector();
}
function pushUndo(before) {
    undoStack.push(before ?? snapshot());
    if (undoStack.length > 120) undoStack.shift();
    redoStack = [];
}
function undo() {
    if (!doc || !undoStack.length) return;
    redoStack.push(snapshot());
    restore(undoStack.pop());
    markDirty();
}
function redo() {
    if (!doc || !redoStack.length) return;
    undoStack.push(snapshot());
    restore(redoStack.pop());
    markDirty();
}
function markDirty(dirty = true) {
    if (!doc) return;
    doc.dirty = dirty;
    $("#doc-dirty").textContent = doc.kind === "npc" ? tr("changes not applied") : tr("unsaved changes");
    $("#doc-dirty").classList.toggle("hidden", !dirty);
}

function loadDoc(message) {
    closed.clear();
    const nodes = flatten(message.root, "start", new Map());
    doc = {
        kind: message.kind, key: message.key, title: message.title, file: message.file || null, custom: !!message.custom,
        nodes, start: { x: 0, y: 0 }, dirty: false, scope: message.scope || {}, placed: true,
    };
    undoStack = []; redoStack = [];
    selected = new Set(); selectedWire = null; errorNode = null;
    const root = rootNode();
    const placed = [...nodes.values()].every(node => Number.isFinite(node.x) && Number.isFinite(node.y));
    if (root && Number.isFinite(root.x)) doc.start = { x: root.x - 130, y: root.y };
    for (const node of nodes.values()) { if (!Number.isFinite(node.x)) node.x = 0; if (!Number.isFinite(node.y)) node.y = node.order * 60; }
    renderHeader();
    setDocOpen(true);
    // The layout is counted from the sizes of nodes, so only while editing.
    if (!placed) { doc.placed = false; if (reading) renderAll(); else ensureLayout(); } else renderAll();
    frameStart();
    renderInspector();
    renderLiveBar();
    $("#stale").classList.add("hidden");
}
function newTreeDoc() {
    loadDoc({ kind: "tree", key: "", title: tr("new tree"), root: { id: "n0", type: "Selector", name: "", args: { abort: "LowerPriority" }, children: [] } });
    markDirty(true);
}

// ---------------------------------------------------------------- rendering
const world = $("#world"), nodesLayer = $("#nodes"), wires = $("#wires"), canvas = $("#canvas");

function applyView() {
    world.style.transform = `translate(${view.x}px, ${view.y}px) scale(${view.z})`;
    // The background grid moves with the diagram; at a small zoom every fifth line.
    const step = 20 * view.z * (view.z < 0.6 * uiScale() ? 5 : 1);
    canvas.style.backgroundSize = `${step}px ${step}px`;
    canvas.style.backgroundPosition = `${view.x}px ${view.y}px`;
    $("#st-zoom").textContent = doc ? tr`Scale ${Math.round(100 * view.z / uiScale())}%` : "";
}
function renderHeader() {
    if (!doc) return;
    const person = doc.kind === "npc";
    const item = person ? (npc && String(npc.i) === String(doc.key) ? npc : npcs.find(n => String(n.i) === String(doc.key))) : null;
    $("#doc-name").textContent = person ? (item ? item.name : doc.title) : (doc.key || tr("New tree"));
    $("#doc-dot").style.background = item ? item.color : "#8a63b8";
    $("#doc-sub").textContent = person
        ? [item && item.label, item && item.health && tr`health ${item.health}`, doc.custom ? tr("has its own tree") : ""].filter(Boolean).join(" · ")
        : [doc.file ? tr`tree from the file ${doc.file}` : tr("tree without a file yet"), npc ? "" : tr("click the character you want to test it on")].filter(Boolean).join(" · ");
    $("#doc-back").classList.toggle("hidden", person || !npc);
    if (npc) $("#doc-back").textContent = tr("Back: ") + npc.name;
    $("#doc-dirty").classList.toggle("hidden", !doc.dirty);
    $("#apply").textContent = person ? tr("Apply") : npc ? tr("Test: ") + npc.name : tr("Test");
    $("#save").textContent = !person && doc.key ? tr("Save") : tr("Save as...");
}

function renderAll() {
    nodesLayer.textContent = "";
    dom.clear();
    if (!doc) { wires.textContent = ""; return; }
    if (reading) { renderFlow(); return; }
    const connected = connectedSet();
    nodesLayer.append(startElement());
    for (const node of doc.nodes.values()) {
        const element = nodeElement(node);
        if (!connected.has(node.id)) element.classList.add("loose");
        nodesLayer.append(element);
    }
    measure();
    renderOrders();
    renderWires();
    applyLive();
}
function measure() {
    for (const [id, element] of dom) sizes.set(id, { w: element.offsetWidth, h: element.offsetHeight });
}
function startElement() {
    const element = el("div", "node start cat-start");
    element.dataset.id = "start";
    element.style.left = doc.start.x + "px";
    element.style.top = doc.start.y + "px";
    const head = el("div", "head");
    head.append(el("span", "title", tr("Start")));
    const out = el("span", "pin out");
    out.dataset.pin = "out";
    element.append(head, out);
    dom.set("start", element);
    return element;
}
// A node shows only its name and one line "what it does"; fields are edited under the diagram (renderInspector).
function nodeElement(node) {
    const category = categoryFor(node);
    const element = el("div", "node " + category.cls);
    element.dataset.id = node.id;
    element.style.left = node.x + "px";
    element.style.top = node.y + "px";
    if (selected.has(node.id)) element.classList.add("selected");
    if (errorNode === node.id) element.classList.add("error");

    const head = el("div", "head"), text = el("div", "text"), title = titleOf(node);
    head.append(el("span", "order hidden"), el("span", "title", title));
    if (title !== node.type) head.append(el("span", "type", node.type));
    const summary = node.type === "Use" && !node.name && node.args.tree ? tr("ready tree") : L.summary(node.type, node.args);
    const line = [node.name && node.type !== "Use" ? L.node(node.type) : "", summary].filter(Boolean).join(": ");
    if (line) text.append(el("div", "sum", line));
    if (node.type === "Use" && node.args.tree && !isBinding(node.args.tree)) {
        const open = el("button", "open", tr("Open the tree"));
        open.dataset.action = "open-tree";
        text.append(el("div", "live"), open);
    } else text.append(el("div", "live"));
    const input = el("span", "pin in");
    input.dataset.pin = "in";
    element.append(head, text, input);
    if (canParent(node)) {
        const out = el("span", "pin out");
        out.dataset.pin = "out";
        element.append(out);
    }
    dom.set(node.id, element);
    return element;
}
function categoryFor(node) { return node.type === "Use" ? { cls: "cat-use" } : categoryOf(typeOf(node)); }
function titleOf(node) { return node.name || (node.type === "Use" && node.args.tree) || L.node(node.type); }
function fieldElement(node, param) {
    const value = node.args[param.name];
    const shown = display(param.kind, value);
    let field;
    if (param.kind === "enum" || param.kind === "bool") {
        field = el("select");
        const options = param.kind === "bool" ? ["true", "false"] : (param.options || []);
        field.append(new Option(param.default ? tr`${L.option(param.default)} (default)` : tr("not set"), ""));
        for (const option of options) field.append(new Option(L.option(option), option));
        if (shown && !options.includes(shown)) field.append(new Option(shown, shown));
        field.value = shown;
    } else if (COMPLEX.has(param.kind)) {
        field = el("textarea");
        field.value = shown;
        field.rows = 3;
        field.placeholder = param.default || "";
        field.spellcheck = false;
    } else {
        field = el("input");
        field.value = shown;
        field.placeholder = param.default ?? "";
        if (SUGGEST[param.kind]) field.setAttribute("list", "dl-" + SUGGEST[param.kind]);
        field.spellcheck = false;
    }
    field.classList.toggle("bind", isBinding(value));
    let before = null;
    field.addEventListener("focus", () => { before = snapshot(); });
    field.addEventListener("change", () => { commitField(node.id, param, field.value, before); field.classList.toggle("bind", isBinding(node.args[param.name])); });
    field.addEventListener("keydown", event => { if (event.key === "Enter" && field.tagName !== "TEXTAREA") field.blur(); });
    return field;
}
function commitField(id, param, text, before) {
    const node = doc && doc.nodes.get(id);
    if (!node) return;
    const value = parse(param.kind, text);
    if (JSON.stringify(value) === JSON.stringify(node.args[param.name])) return;
    pushUndo(before || snapshot());
    if (value === undefined) delete node.args[param.name]; else node.args[param.name] = value;
    markDirty();
    refreshNode(id);
}
function refreshNode(id) {
    if (reading) { renderAll(); return; }
    const node = doc.nodes.get(id), element = dom.get(id);
    if (!node || !element) return;
    const fresh = nodeElement(node);
    if (element.classList.contains("loose")) fresh.classList.add("loose");
    element.replaceWith(fresh);
    measure();
    renderOrders();
    renderWires();
    applyLive();
}
function renderOrders() {
    if (!doc) return;
    $("#st-nodes").textContent = tr`Nodes: ${doc.nodes.size}`;
    for (const [id, element] of dom) {
        if (id === "start") continue;
        const node = doc.nodes.get(id);
        const badge = element.querySelector(".order");
        const siblings = node.parent ? childrenOf(node.parent) : [];
        if (siblings.length > 1) { badge.textContent = String(siblings.indexOf(node) + 1); badge.classList.remove("hidden"); }
        else badge.classList.add("hidden");
        const out = element.querySelector(".pin.out");
        if (out) out.classList.toggle("empty", !childrenOf(id).length);
    }
    const startOut = dom.get("start")?.querySelector(".pin.out");
    if (startOut) startOut.classList.toggle("empty", !rootNode());
}
function pinOut(id) {
    const node = id === "start" ? doc.start : doc.nodes.get(id);
    const size = sizes.get(id) || { w: 210 };
    return { x: node.x + size.w, y: node.y + PIN_Y };
}
function pinIn(id) {
    const node = doc.nodes.get(id);
    return { x: node.x, y: node.y + PIN_Y };
}
// Links at right angles: children of one node share a trunk.
function route(a, b, stub = 16) {
    if (b.x >= a.x + stub + 6) return `M ${a.x} ${a.y} H ${a.x + stub} V ${b.y} H ${b.x}`;
    const middle = (a.y + b.y) / 2;
    return `M ${a.x} ${a.y} H ${a.x + stub} V ${middle} H ${b.x - stub} V ${b.y} H ${b.x}`;
}
const PIN_Y = 12;   // the middle of the header of a node (BT-EDITOR.CSS: .head)
const SVG = "http://www.w3.org/2000/svg";
function renderWires(temp) {
    if (reading) { renderFlowWires(); return; }
    wires.textContent = "";
    if (!doc) return;
    const connected = connectedSet(), lines = [], hits = [];
    for (const node of doc.nodes.values()) {
        if (!node.parent || (node.parent !== "start" && !doc.nodes.has(node.parent))) continue;
        const d = route(pinOut(node.parent), pinIn(node.id));
        const path = document.createElementNS(SVG, "path");
        path.setAttribute("d", d);
        const state = liveState(node.id);
        const classes = [];
        if (!connected.has(node.id)) classes.push("loose");
        if (selectedWire === node.id) classes.push("sel");
        else if (state && state.status === 0) classes.push("run");
        else if (state && state.age <= 3) classes.push(state.status === 1 ? "ok" : "fail");
        path.setAttribute("class", classes.join(" "));
        const hit = document.createElementNS(SVG, "path");
        hit.setAttribute("d", d);
        hit.setAttribute("class", "hit");
        hit.dataset.wire = node.id;
        lines.push({ path, top: classes.includes("sel") ? 2 : classes.includes("run") ? 1 : 0 });
        hits.push(hit);
    }
    // The active branch on top: the shared trunk has its colour and not that of the last child.
    lines.sort((a, b) => a.top - b.top);
    wires.append(...lines.map(line => line.path), ...hits);
    if (temp) {
        const path = document.createElementNS(SVG, "path");
        path.setAttribute("d", route(temp.from, temp.to));
        path.setAttribute("class", "temp");
        wires.append(path);
    }
}
function setNodePosition(id) {
    const element = dom.get(id);
    const node = id === "start" ? doc.start : doc.nodes.get(id);
    element.style.left = node.x + "px";
    element.style.top = node.y + "px";
}
function setSelection(ids) {
    selected = new Set(ids);
    selectedWire = null;
    if (reading) markFlowSelection();
    else for (const [id, element] of dom) element.classList.toggle("selected", selected.has(id));
    renderInspector();
    renderWires();
}

// ---------------------------------------------------------------- layout and view
function autoLayout(undoable = true) {
    if (!doc || reading) return;
    if (undoable) pushUndo();
    measure();
    const gapX = 40, gapY = 12;
    let cursor = doc.start.y;
    const place = (id, x) => {
        const node = doc.nodes.get(id), size = sizes.get(id) || { w: 220, h: 60 };
        node.x = x;
        const kids = childrenOf(id);
        if (!kids.length) {
            node.y = cursor;
            cursor += size.h + gapY;
            return;
        }
        const firstTop = cursor;
        for (const child of kids) place(child.id, x + size.w + gapX);
        const first = doc.nodes.get(kids[0].id), last = doc.nodes.get(kids[kids.length - 1].id);
        const bottom = last.y + (sizes.get(last.id)?.h || 60);
        node.y = Math.max(firstTop, (first.y + bottom) / 2 - size.h / 2);
        cursor = Math.max(cursor, node.y + size.h + gapY);
    };
    const root = rootNode();
    const startWidth = sizes.get("start")?.w || 170;
    if (root) {
        place(root.id, doc.start.x + startWidth + gapX);
        doc.start.y = root.y;
    }
    cursor += 60;
    for (const node of doc.nodes.values()) if (!node.parent || (node.parent !== "start" && !doc.nodes.has(node.parent))) { node.parent = null; place(node.id, doc.start.x + startWidth + gapX); }
    for (const id of dom.keys()) setNodePosition(id);
    renderOrders();
    renderWires();
    if (undoable) markDirty();
}
function bounds(ids) {
    let minX = Infinity, minY = Infinity, maxX = -Infinity, maxY = -Infinity;
    for (const id of ids) {
        const node = id === "start" ? doc.start : doc.nodes.get(id);
        const size = sizes.get(id) || { w: 210, h: 60 };
        minX = Math.min(minX, node.x); minY = Math.min(minY, node.y);
        maxX = Math.max(maxX, node.x + size.w); maxY = Math.max(maxY, node.y + size.h);
    }
    return { minX, minY, maxX, maxY };
}
// Scale of the screen: at zoom 1 the text of nodes is as large as the text of panels.
function uiScale() { return parseFloat(getComputedStyle(document.documentElement).fontSize) / 13; }
function frameAll(ids, smallest = 0.2) {
    if (!doc) return;
    const b = reading ? flowBounds() : bounds(ids || ["start", ...doc.nodes.keys()]);
    const rect = canvas.getBoundingClientRect();
    if (!Number.isFinite(b.minX) || rect.width < 50) return;
    const margin = 28, width = b.maxX - b.minX, height = b.maxY - b.minY, scale = uiScale();
    view.z = clamp(Math.min((rect.width - margin * 2) / width, (rect.height - margin * 2) / height), smallest * scale, scale);
    const fitsX = width * view.z <= rect.width - margin, fitsY = height * view.z <= rect.height - margin;
    view.x = fitsX ? (rect.width - width * view.z) / 2 - b.minX * view.z : margin - b.minX * view.z;
    view.y = reading ? margin - b.minY * view.z : fitsY ? (rect.height - height * view.z) / 2 - b.minY * view.z : Math.min(margin - b.minY * view.z, rect.height / 2 - (doc.start.y + PIN_Y) * view.z);
    applyView();
}
// After opening the text has to be readable: a large tree begins at Start instead of shrinking to a stamp.
function frameStart() { frameAll(undefined, 0.95); }
function focusNode(id) {
    if (reading) { flowReveal(id, true); return; }
    const node = doc && doc.nodes.get(id);
    if (!node) return;
    const rect = canvas.getBoundingClientRect();
    const size = sizes.get(id) || { w: 230, h: 60 };
    view.x = rect.width / 2 - (node.x + size.w / 2) * view.z;
    view.y = rect.height / 2 - (node.y + size.h / 2) * view.z;
    applyView();
}
// The panel of fields makes the canvas smaller: move the view just enough to see the whole chosen node.
function revealNode(id) {
    if (reading) { flowReveal(id, false); return; }
    const node = doc && doc.nodes.get(id);
    if (!node) return;
    const rect = canvas.getBoundingClientRect(), size = sizes.get(id) || { w: 230, h: 60 }, margin = 16;
    const left = node.x * view.z + view.x, top = node.y * view.z + view.y;
    const right = left + size.w * view.z, bottom = top + size.h * view.z;
    if (right > rect.width - margin) view.x -= right - rect.width + margin; else if (left < margin) view.x += margin - left;
    if (bottom > rect.height - margin) view.y -= bottom - rect.height + margin; else if (top < margin) view.y += margin - top;
    applyView();
}
function toWorld(clientX, clientY) {
    const rect = canvas.getBoundingClientRect();
    return { x: (clientX - rect.left - view.x) / view.z, y: (clientY - rect.top - view.y) / view.z };
}

// ---------------------------------------------------------------- overview: "WHEN / DOES" cards (model: BT-FLOW.JS)
const CARD_W = 300, ROOT_W = 170, CARD_GAP_X = 38, CARD_GAP_Y = 14;
let flow = null;                 // { root, cards } ostatnio narysowane
const cardDom = new Map();       // karta -> { element, x, y, h, wires: [{ row, card }] }
const rowDom = new Map();        // id wiersza -> element (pierwszy z tym id)
const closed = new Set();        // ids of the rows of branches whose cards are folded

function setReading(on) {
    if (reading === on) { syncMode(); return; }
    const keep = [...selected].filter(id => doc && doc.nodes.has(id));
    reading = on;
    syncMode();
    selected = new Set(keep.slice(0, 1));
    selectedWire = null;
    hidePalette();
    if (!doc) return;
    if (on) renderAll(); else ensureLayout();
    renderInspector();
    frameStart();
    if (selected.size) focusNode([...selected][0]);
}
function syncMode() {
    document.body.classList.toggle("reading", reading);
    $("#mode-read").classList.toggle("on", reading);
    $("#mode-edit").classList.toggle("on", !reading);
}
function ensureLayout() {
    renderAll();
    if (doc.placed) return;
    doc.placed = true;
    autoLayout(false);
}
function libraryTrees() { return Object.fromEntries((catalog?.trees || []).map(tree => [tree.name, tree.tree])); }

function flowRow(row) {
    const element = el("div", "row " + row.kind);
    element.dataset.rid = row.id;
    element.style.paddingLeft = 9 + (row.indent || 0) * 14 + "px";
    if (row.kind === "when" || row.kind === "check") element.append(el("i", "mark"));
    const text = el("span", "what");
    if (row.prefix) text.append(el("em", "", row.prefix + " "));
    if (row.tags && row.tags.length) text.append(el("em", "", row.tags.join(", ") + (row.text ? ": " : ":")));
    if (row.name && row.kind !== "when" && row.kind !== "check") text.append(el("b", "", row.name + (row.text ? ": " : ":")));
    text.append(row.kind === "group" && row.text ? row.text + ":" : row.text || "");
    element.append(text);
    if (row.name && (row.kind === "when" || row.kind === "check")) element.title = row.name;
    if (row.test) element.append(el("span", "is"));
    if (row.kind === "branch") {
        const shut = closed.has(row.id);
        const fold = el("button", "fold", shut ? "+" : "−");
        fold.dataset.fold = row.id;
        fold.title = shut ? tr`Show branches: ${row.cards.length}` : tr("Fold branches");
        element.append(fold);
    }
    row.element = element;
    if (!rowDom.has(row.id)) rowDom.set(row.id, element);
    return element;
}
function flowCard(card) {
    const element = el("section", "card");
    const head = el("div", "card-head");
    head.dataset.rid = card.core;
    if (card.order) head.append(el("span", "order", card.order + "."));
    head.append(el("span", "title", card.title));
    if (card.tree && card.tree !== card.title) head.append(el("span", "type", card.tree));
    element.append(head);
    if (!rowDom.has(card.core)) rowDom.set(card.core, head);
    const section = (label, rows, cls) => {
        const box = el("div", "part " + cls);
        box.append(el("div", "label", label));
        for (const row of rows) box.append(flowRow(row));
        element.append(box);
    };
    if (card.when.length) section(tr("WHEN"), card.when, "when");
    else if (card.otherwise) element.append(el("div", "part when otherwise", card.otherwise));
    if (card.rows.length) section(tr("DOES"), card.rows, "does");
    return element;
}
function renderFlow() {
    cardDom.clear(); rowDom.clear();
    const root = rootNode();
    flow = window.BTE_FLOW.build(root ? serialize(root) : null, libraryTrees(), doc.scope);
    if (!flow.root) { nodesLayer.append(el("div", "row", tr("Empty tree: add nodes in the editing view."))); wires.textContent = ""; return; }
    // All cards first (their heights are needed), then the layout: children start at the height of their parent.
    const visit = card => {
        const element = flowCard(card);
        if (card === flow.root) element.classList.add("root");
        const entry = { element, x: 0, y: 0, h: 0, wires: [] };
        cardDom.set(card, entry);
        nodesLayer.append(element);
        for (const row of card.rows) if (row.kind === "branch" && !closed.has(row.id)) for (const next of row.cards) { entry.wires.push({ row, card: next }); visit(next); }
    };
    visit(flow.root);
    for (const entry of cardDom.values()) entry.h = entry.element.offsetHeight;
    const place = (card, x, y) => {
        const entry = cardDom.get(card);
        entry.w = card === flow.root ? ROOT_W : CARD_W;
        entry.x = x; entry.y = y;
        entry.element.style.left = x + "px";
        entry.element.style.top = y + "px";
        let below = y;
        for (const wire of entry.wires) below = place(wire.card, x + entry.w + CARD_GAP_X, below);
        return Math.max(below, y + entry.h + CARD_GAP_Y);
    };
    place(flow.root, 0, 0);
    $("#st-nodes").textContent = tr`Cards: ${cardDom.size}`;
    $("#fold").textContent = closed.size ? tr("Unfold") : tr("Fold");
    markFlowSelection();
    applyFlowLive();
    renderFlowWires();
}
function renderFlowWires() {
    wires.textContent = "";
    if (!doc || !flow) return;
    const lines = [];
    for (const entry of cardDom.values()) {
        const branches = [...new Set(entry.wires.map(wire => wire.row))].reverse();   // a separate trunk for every branch of a card
        for (const { row, card } of entry.wires) {
            const target = cardDom.get(card), running = card.ids.some(id => liveState(id)?.status === 0);
            const path = document.createElementNS(SVG, "path");
            path.setAttribute("d", route({ x: entry.x + entry.w, y: entry.y + row.element.offsetTop + 11 }, { x: target.x, y: target.y + PIN_Y },
                12 + Math.max(0, branches.indexOf(row)) * 9));
            if (running) path.setAttribute("class", "run");
            lines.push({ path, running });
        }
    }
    lines.sort((a, b) => a.running - b.running);
    wires.append(...lines.map(line => line.path));
}
// Whether the condition is met now (null: unknown) and what the present value is.
function testCondition(row) {
    if (!row.test || !live || !npc || live.i !== npc.i) return null;
    const { key, op, value } = row.test, world = key.startsWith("global.");
    const found = world ? live.world?.[key.slice(7)] : (live.board || []).find(([name]) => name.toLowerCase() === key.toLowerCase())?.[1];
    const has = found !== undefined && found !== null, now = has ? String(found) : "";
    if (typeof value === "string" && value.startsWith("$")) return null;
    let met;
    if (op === "exists") met = has;
    else if (op === "missing") met = !has;
    else if (op === "==" || op === "!=") met = (now.toLowerCase() === String(value).toLowerCase()) === (op === "==");
    else {
        const n = Number(now), v = Number(value);
        met = has && (op === "<" ? n < v : op === "<=" ? n <= v : op === ">" ? n > v : n >= v);
    }
    const shown = op === "exists" || op === "missing" ? "" : !has ? tr("none") : L.value(now.toLowerCase() === "true" ? "true" : now.toLowerCase() === "false" ? "false" : now);
    return { met: row.negate ? !met : met, shown };
}
function applyFlowLive() {
    if (!flow) return;
    for (const [card, entry] of cardDom) {
        const states = card.ids.map(liveState).filter(Boolean);
        entry.element.classList.toggle("run", states.some(state => state.status === 0));
        for (const row of [...card.when, ...card.rows]) {
            const state = row.ids.map(liveState).find(one => one && one.status === 0);
            row.element.classList.toggle("run", !!state && row.kind !== "when");
            const mark = row.element.querySelector(".mark");
            if (!mark) continue;
            const result = testCondition(row);
            mark.className = "mark" + (result ? result.met ? " yes" : " no" : row.test ? "" : " info");
            const is = row.element.querySelector(".is");
            if (is) is.textContent = result && !result.met && result.shown ? tr("now: ") + result.shown : "";
        }
    }
}
function markFlowSelection() {
    for (const element of nodesLayer.querySelectorAll("[data-rid]")) element.classList.toggle("selected", selected.has(element.dataset.rid));
}
function flowBounds() {
    let maxX = CARD_W, maxY = 60;
    for (const entry of cardDom.values()) { maxX = Math.max(maxX, entry.x + entry.w); maxY = Math.max(maxY, entry.y + entry.h); }
    return { minX: 0, minY: 0, maxX, maxY };
}
function flowReveal(id, center) {
    const element = rowDom.get(id);
    if (!element) return;
    for (const entry of cardDom.values()) {
        if (!entry.element.contains(element)) continue;
        const rect = canvas.getBoundingClientRect(), margin = 16, z = view.z;
        const left = entry.x * z + view.x, right = left + entry.w * z, top = (entry.y + element.offsetTop) * z + view.y, bottom = top + element.offsetHeight * z;
        if (center) { view.x += rect.width / 2 - (left + right) / 2; view.y += rect.height / 2 - (top + bottom) / 2; }
        else {
            if (right > rect.width - margin) view.x -= right - rect.width + margin; else if (left < margin) view.x += margin - left;
            if (bottom > rect.height - margin) view.y -= bottom - rect.height + margin; else if (top < margin) view.y += margin - top;
        }
        applyView();
        return;
    }
}
function toggleFold(id) {
    if (closed.has(id)) closed.delete(id); else closed.add(id);
    renderAll();
}
// Fold: only the modules of the highest level stay.
function foldAll() {
    if (closed.size) closed.clear();
    else for (const card of flow?.cards || []) if (card !== flow.root) for (const row of card.rows) if (row.kind === "branch") closed.add(row.id);
    renderAll();
    frameStart();
}
function showActive() {
    let last = null;
    for (const [card, entry] of cardDom) if (entry.element.classList.contains("run")) last = card;
    if (last) flowReveal(last.core, true); else toast(tr("The active branch is not visible now."));
}
// A row from inside a subtree: only a view here, it is changed in its own tree.
function renderFlowInspector(box, id) {
    const parts = id.split(">"), trees = libraryTrees();
    let vars = doc.scope, node = null, tree = null, level = [rootNode() && serialize(rootNode())];
    const find = (list, wanted) => { for (const one of list) { if (!one) continue; if (one.id === wanted) return one; const inner = find(one.children || [], wanted); if (inner) return inner; } return null; };
    for (const part of parts) {
        node = find(level, part);
        if (!node) break;
        if (node.type !== "Use" || part === parts[parts.length - 1]) continue;
        const get = value => typeof value === "string" && value.startsWith("$") ? vars[value.slice(1)] ?? value : value;
        tree = get(node.args.tree);
        const given = {};
        for (const [key, value] of Object.entries(node.args.with || {})) given[key] = get(value);
        vars = { ...vars, ...given };
        level = [trees[tree]];
    }
    box.textContent = "";
    box.classList.toggle("hidden", !node);
    if (!node) return;
    box.scrollTop = 0;
    const type = typeOf(node), head = el("div", "type-head " + categoryFor(node).cls), open = el("button", "", tr("Open the tree ") + tree);
    open.addEventListener("click", () => openTree(String(tree)));
    head.append(el("span", "chip"), el("b", "", node.name || L.node(node.type)), el("span", "tech", node.type), open);
    const fields = el("div", "fields");
    for (const param of type.params) {
        const raw = node.args[param.name];
        if (raw === undefined) continue;
        const field = el("div", "field"), label = el("label", "", L.field(param.name)), bound = isBinding(raw) ? vars[raw.slice(1)] : undefined;
        label.append(el("span", "tech", param.name));
        field.append(label, el("div", "fixed", display(param.kind, bound === undefined ? raw : bound) + (bound === undefined ? "" : `   (${raw})`)));
        fields.append(field);
    }
    box.append(head, fields, el("div", "help", tr`This is a part of the tree '${tree}'. Open it to change something; the change will work wherever this tree is used.`));
}

// ---------------------------------------------------------------- editing operations
function addNode(type, at, extra = {}, undoable = true) {
    if (undoable) pushUndo();
    const node = { id: newId(), type, name: "", args: {}, parent: null, x: at.x, y: at.y, order: doc.nodes.size, ...extra };
    doc.nodes.set(node.id, node);
    return node;
}
function connect(parentId, childId) {
    if (parentId === childId) return false;
    const parent = parentId === "start" ? { id: "start" } : doc.nodes.get(parentId);
    const child = doc.nodes.get(childId);
    if (!parent || !child || !canParent(parent)) { toast(tr("This node cannot have children (a leaf)."), "err"); return false; }
    if (parentId !== "start" && isAncestor(childId, parentId)) { toast(tr("This link would make a loop."), "err"); return false; }
    const arity = parentId === "start" ? "one" : typeOf(parent).arity;
    if (arity === "one") for (const other of childrenOf(parentId)) if (other.id !== childId) other.parent = null;
    child.parent = parentId;
    return true;
}
function deleteSelection() {
    if (!doc) return;
    if (selectedWire) {
        pushUndo();
        const child = doc.nodes.get(selectedWire);
        if (child) child.parent = null;
        selectedWire = null;
        markDirty();
        renderAll();
        return;
    }
    const ids = [...selected].filter(id => doc.nodes.has(id));
    if (!ids.length) return;
    pushUndo();
    for (const id of ids) {
        for (const child of childrenOf(id)) child.parent = null;
        doc.nodes.delete(id);
    }
    selected.clear();
    markDirty();
    renderAll();
    renderInspector();
}
function copySelection() {
    if (!doc) return;
    const ids = new Set([...selected].filter(id => doc.nodes.has(id)));
    if (!ids.size) return;
    clipboard = [...ids].map(id => {
        const node = doc.nodes.get(id);
        return { ...node, args: JSON.parse(JSON.stringify(node.args)), parent: ids.has(node.parent) ? node.parent : null };
    });
    toast(tr`Nodes copied: ${clipboard.length}`);
}
function paste(at) {
    if (!doc || !clipboard || !clipboard.length) return;
    pushUndo();
    const minX = Math.min(...clipboard.map(n => n.x)), minY = Math.min(...clipboard.map(n => n.y));
    const map = new Map(clipboard.map(n => [n.id, newIdReserved()]));
    const created = [];
    for (const source of clipboard) {
        const node = { ...source, id: map.get(source.id), args: JSON.parse(JSON.stringify(source.args)), parent: source.parent ? map.get(source.parent) : null,
            x: at.x + (source.x - minX), y: at.y + (source.y - minY) };
        doc.nodes.set(node.id, node);
        created.push(node.id);
    }
    markDirty();
    renderAll();
    setSelection(created);
}
const reserved = new Set();
function newIdReserved() {
    let id;
    do id = newId(); while (reserved.has(id));
    reserved.add(id);
    return id;
}
function duplicate() {
    if (!selected.size) return;
    copySelection();
    const b = bounds([...selected].filter(id => doc.nodes.has(id)));
    paste({ x: b.minX + 40, y: b.maxY + 30 });
}

// ---------------------------------------------------------------- pointer interaction
let drag = null;

canvas.addEventListener("contextmenu", event => event.preventDefault());
canvas.addEventListener("mousedown", event => {
    if (!doc) return;
    hidePalette();
    const target = event.target;
    if (target.closest("input, select, textarea")) return;
    if (reading && event.button === 0) {
        const fold = target.closest("[data-fold]"), row = target.closest("[data-rid]");
        if (fold) { toggleFold(fold.dataset.fold); event.preventDefault(); return; }
        if (row) { setSelection([row.dataset.rid]); revealNode(row.dataset.rid); event.preventDefault(); return; }
    }
    const wire = target.dataset && target.dataset.wire;
    if (wire && event.button === 0) {
        if (event.altKey) { selectedWire = wire; deleteSelection(); return; }
        selected.clear();
        for (const element of dom.values()) element.classList.remove("selected");
        selectedWire = wire;
        renderWires();
        renderInspector();
        return;
    }
    const nodeElement = target.closest(".node");
    const point = toWorld(event.clientX, event.clientY);
    if (nodeElement && event.button === 0) {
        const id = nodeElement.dataset.id;
        const pin = target.dataset.pin;
        if (pin === "out") { startConnect(id, point); event.preventDefault(); return; }
        if (pin === "in" && id !== "start") {
            const node = doc.nodes.get(id);
            if (node.parent) {
                pushUndo();
                const from = node.parent;
                node.parent = null;
                markDirty();
                renderAll();
                startConnect(from, point, true);
                event.preventDefault();
                return;
            }
        }
        const action = target.dataset.action || target.closest("[data-action]")?.dataset.action;
        if (action === "open-tree") { openTree(String(doc.nodes.get(id).args.tree)); return; }
        if (event.ctrlKey) {
            const next = new Set(selected);
            if (next.has(id)) next.delete(id); else next.add(id);
            setSelection(next);
            return;
        }
        if (!selected.has(id)) setSelection([id]);
        const moving = new Set(id === "start" ? ["start"] : selected);
        if (event.shiftKey) for (const one of [...moving]) for (const inner of one === "start" ? [...doc.nodes.keys()] : descendants(one)) moving.add(inner);
        drag = { kind: "move", start: point, before: snapshot(), moved: false,
            items: [...moving].map(one => ({ id: one, x: (one === "start" ? doc.start : doc.nodes.get(one)).x, y: (one === "start" ? doc.start : doc.nodes.get(one)).y })) };
        event.preventDefault();
        return;
    }
    if (event.button === 0 && event.ctrlKey && !reading) {
        drag = { kind: "marquee", start: { x: event.clientX, y: event.clientY }, base: new Set(selected) };
        return;
    }
    if (event.button === 0 || event.button === 1) {
        if (event.button === 0 && !event.ctrlKey) setSelection([]);
        drag = { kind: "pan", x: event.clientX, y: event.clientY, vx: view.x, vy: view.y };
        canvas.classList.add("panning");
        event.preventDefault();
    }
});
canvas.addEventListener("dblclick", event => {
    if (!doc || reading || event.target.closest(".node")) return;
    showPalette(event.clientX, event.clientY, null);
});
canvas.addEventListener("mouseup", event => {
    if (event.button === 2 && doc && !reading && !event.target.closest(".node")) showPalette(event.clientX, event.clientY, null);
});
function startConnect(from, point, detached) {
    drag = { kind: "connect", from, to: point, detached };
    renderWires({ from: pinOut(from), to: point });
}
window.addEventListener("mousedown", event => { mouse = { x: event.clientX, y: event.clientY }; }, true);
// Keyboard actions at the cursor; with the cursor off the canvas they go to its middle.
function mouseOnCanvas() {
    const box = canvas.getBoundingClientRect();
    if (mouse.x >= box.left && mouse.x <= box.right && mouse.y >= box.top && mouse.y <= box.bottom) return mouse;
    return { x: box.left + box.width / 2, y: box.top + box.height / 2 };
}
window.addEventListener("mousemove", event => {
    mouse = { x: event.clientX, y: event.clientY };
    if (!drag) return;
    if (drag.kind === "pan") {
        view.x = drag.vx + event.clientX - drag.x;
        view.y = drag.vy + event.clientY - drag.y;
        applyView();
    } else if (drag.kind === "move") {
        const point = toWorld(event.clientX, event.clientY);
        const dx = point.x - drag.start.x, dy = point.y - drag.start.y;
        if (Math.abs(dx) + Math.abs(dy) > 2) drag.moved = true;
        for (const item of drag.items) {
            const node = item.id === "start" ? doc.start : doc.nodes.get(item.id);
            node.x = Math.round(item.x + dx);
            node.y = Math.round(item.y + dy);
            setNodePosition(item.id);
        }
        renderWires();
    } else if (drag.kind === "connect") {
        drag.to = toWorld(event.clientX, event.clientY);
        renderWires({ from: pinOut(drag.from), to: drag.to });
    } else if (drag.kind === "marquee") {
        const box = $("#marquee"), rect = canvas.getBoundingClientRect();
        const x1 = Math.min(drag.start.x, event.clientX), y1 = Math.min(drag.start.y, event.clientY);
        const x2 = Math.max(drag.start.x, event.clientX), y2 = Math.max(drag.start.y, event.clientY);
        box.classList.remove("hidden");
        Object.assign(box.style, { left: x1 - rect.left + "px", top: y1 - rect.top + "px", width: x2 - x1 + "px", height: y2 - y1 + "px" });
        const a = toWorld(x1, y1), b = toWorld(x2, y2);
        const inside = [...doc.nodes.values()].filter(node => {
            const size = sizes.get(node.id) || { w: 210, h: 60 };
            return node.x < b.x && node.x + size.w > a.x && node.y < b.y && node.y + size.h > a.y;
        }).map(node => node.id);
        selected = new Set([...drag.base, ...inside]);
        for (const [id, element] of dom) element.classList.toggle("selected", selected.has(id));
    }
});
window.addEventListener("mouseup", event => {
    if (!drag) return;
    const current = drag;
    drag = null;
    canvas.classList.remove("panning");
    if (current.kind === "move") {
        if (current.moved) { pushUndo(current.before); markDirty(); renderOrders(); renderWires(); }
        else if (selected.size === 1) revealNode([...selected][0]);
    } else if (current.kind === "connect") {
        const element = document.elementFromPoint(event.clientX, event.clientY);
        const target = element && element.closest && element.closest(".node");
        if (target && target.dataset.id !== "start" && target.dataset.id !== current.from) {
            if (!current.detached) pushUndo();
            if (connect(current.from, target.dataset.id)) markDirty();
            renderAll();
        } else if (!target && element && element.closest && element.closest("#canvas")) {
            showPalette(event.clientX, event.clientY, current.from, current.detached);
            renderWires({ from: pinOut(current.from), to: current.to });
            return;
        } else renderWires();
    } else if (current.kind === "marquee") {
        $("#marquee").classList.add("hidden");
        setSelection(selected);
    }
});
canvas.addEventListener("wheel", event => {
    if (!doc) return;
    event.preventDefault();
    const rect = canvas.getBoundingClientRect();
    const before = toWorld(event.clientX, event.clientY);
    view.z = clamp(view.z * (event.deltaY < 0 ? 1.12 : 1 / 1.12), 0.2 * uiScale(), 1.8 * uiScale());
    view.x = event.clientX - rect.left - before.x * view.z;
    view.y = event.clientY - rect.top - before.y * view.z;
    applyView();
}, { passive: false });

// ---------------------------------------------------------------- palette
let palette = { connectFrom: null, at: null, items: [], active: 0, detached: false };
function paletteItems() {
    const items = [];
    const byCategory = new Map();
    for (const type of types.values()) {
        if (!byCategory.has(type.category)) byCategory.set(type.category, []);
        byCategory.get(type.category).push(type);
    }
    for (const category of [...byCategory.keys()].sort()) {
        for (const type of byCategory.get(category)) {
            if (type.name === "Use") continue;
            items.push({ label: L.node(type.name), hint: type.description, group: category.replace(/^\d+\.\s*/, ""), type: type.name, cls: categoryOf(type).cls, search: type.name });
        }
    }
    for (const tree of catalog?.trees || [])
        items.push({ label: tree.name, hint: (tree.params.length ? tr("parameters: ") + tree.params.join(", ") + " · " : "") + (tree.file || ""), group: tr("Ready trees"), type: "Use", tree: tree.name, cls: "cat-use" });
    return items;
}
function showPalette(clientX, clientY, connectFrom, detached = false) {
    if (!doc || !catalog) return;
    palette = { connectFrom, at: toWorld(clientX, clientY), items: paletteItems(), active: 0, detached };
    const box = $("#palette");
    box.classList.remove("hidden");
    box.style.left = clamp(clientX, 0, window.innerWidth - 330 * uiScale()) + "px";
    box.style.top = clamp(clientY, 0, Math.max(0, window.innerHeight - 440 * uiScale())) + "px";
    const search = $("#palette-search");
    search.value = "";
    renderPalette();
    setTimeout(() => { search.focus(); $("#palette-list").scrollTop = 0; }, 0);
}
function hidePalette() {
    if ($("#palette").classList.contains("hidden")) return;
    $("#palette").classList.add("hidden");
    if (palette.connectFrom) renderWires();
    palette.connectFrom = null;
}
function filteredPalette() {
    const query = $("#palette-search").value.trim().toLowerCase();
    if (!query) return palette.items;
    return palette.items.filter(item => (item.label + " " + (item.search || "") + " " + item.group + " " + item.hint).toLowerCase().includes(query));
}
function renderPalette() {
    const list = $("#palette-list");
    list.textContent = "";
    const items = filteredPalette();
    palette.active = clamp(palette.active, 0, Math.max(0, items.length - 1));
    let group = null;
    items.slice(0, 200).forEach((item, index) => {
        if (item.group !== group) { group = item.group; list.append(el("div", "group", group)); }
        const row = el("div", "item " + item.cls + (index === palette.active ? " active" : ""));
        row.append(el("span", "swatch"), el("span", "name", item.label));
        const sub = el("span", "sub", item.hint);
        sub.style.gridColumn = "2";
        row.append(sub);
        row.addEventListener("mousedown", event => { event.preventDefault(); choosePalette(item); });
        list.append(row);
    });
    list.querySelector(".active")?.scrollIntoView({ block: "nearest" });
}
function choosePalette(item) {
    const at = palette.at, from = palette.connectFrom, detached = palette.detached;
    palette.connectFrom = null;
    $("#palette").classList.add("hidden");
    // After a detach the undo step is already there: the detach and the new node are one step.
    const node = addNode(item.type, { x: at.x, y: at.y - 17 }, item.tree ? { args: { tree: item.tree } } : {}, !detached);
    if (from) connect(from, node.id);
    markDirty();
    renderAll();
    setSelection([node.id]);
}
$("#palette-search").addEventListener("input", () => { palette.active = 0; renderPalette(); });
$("#palette-search").addEventListener("keydown", event => {
    const items = filteredPalette();
    if (event.key === "ArrowDown") { palette.active = Math.min(items.length - 1, palette.active + 1); renderPalette(); event.preventDefault(); }
    else if (event.key === "ArrowUp") { palette.active = Math.max(0, palette.active - 1); renderPalette(); event.preventDefault(); }
    else if (event.key === "Enter") { if (items[palette.active]) choosePalette(items[palette.active]); event.preventDefault(); }
    else if (event.key === "Escape") { hidePalette(); event.preventDefault(); event.stopPropagation(); }
});

// ---------------------------------------------------------------- inspector
function renderInspector() {
    const box = $("#inspector");
    if (reading && selected.size === 1 && !doc?.nodes.has([...selected][0])) { renderFlowInspector(box, [...selected][0]); return; }
    const ids = doc ? [...selected].filter(id => doc.nodes.has(id)) : [];
    box.classList.toggle("hidden", ids.length !== 1);
    box.textContent = "";
    if (ids.length !== 1) return;
    box.scrollTop = 0;
    const node = doc.nodes.get(ids[0]);
    const type = typeOf(node);
    const head = el("div", "type-head " + categoryFor(node).cls);
    const remove = el("button", "danger", tr("Remove the node"));
    remove.addEventListener("click", deleteSelection);
    head.append(el("span", "chip"), el("b", "", L.node(node.type)), el("span", "tech", node.type));
    if (reading) {
        const go = el("button", "", tr("Show in the editing view"));
        go.addEventListener("click", () => setReading(false));
        head.append(go);
    } else head.append(remove);
    // Like in the properties window of Visual Studio: at the bottom the description of the node or field pointed at now.
    const about = (type.description || "").replace(/`/g, ""), help = el("div", "help", about);
    const explain = (row, text) => {
        row.addEventListener("mouseenter", () => { help.textContent = text; });
        row.addEventListener("mouseleave", () => { help.textContent = about; });
        row.addEventListener("focusin", () => { help.textContent = text; });
    };
    box.append(head);

    const fields = el("div", "fields");
    const nameField = el("div", "field");
    const nameInput = el("input");
    nameInput.value = node.name || "";
    nameInput.placeholder = L.node(node.type);
    let before = null;
    nameInput.addEventListener("focus", () => { before = snapshot(); });
    nameInput.addEventListener("keydown", event => { if (event.key === "Enter") nameInput.blur(); });
    nameInput.addEventListener("change", () => {
        if ((node.name || "") === nameInput.value.trim()) return;
        pushUndo(before);
        node.name = nameInput.value.trim();
        markDirty();
        refreshNode(node.id);
    });
    nameField.append(el("label", "", tr("Own name")), nameInput);
    fields.append(nameField);
    for (const param of type.params) {
        const field = el("div", "field");
        const name = L.field(param.name);
        const human = name[0].toUpperCase() + name.slice(1);
        const label = el("label", "", human + (param.required ? " *" : ""));
        label.append(el("span", "tech", param.name));
        field.append(label, fieldElement(node, param));
        const hint = param.kind === "enum" || param.kind === "bool" ? "" : (param.hint || "") + kindHint(param.kind);
        explain(field, `${human} (${param.name})${param.required ? tr(", required") : ""}${hint ? ": " + hint.replace(/^ · /, "") : ""}`);
        fields.append(field);
    }
    box.append(fields);
    if (node.type === "Use" && node.args.tree) {
        const tree = catalog && catalog.trees.find(t => t.name === node.args.tree);
        if (tree && tree.params.length) box.append(el("div", "muted", tr`This tree uses parameters: ${tree.params.join(", ")}. Give them in the field 'Parameters' or the character has them.`));
    }
    box.append(help);
}
function kindHint(kind) {
    switch (kind) {
        case "range": return tr(" · e.g. 3 or 2-5");
        case "lines": case "anims": return tr(" - a line = one variant");
        case "with": return tr(" - a line: name = value");
        case "json": return " · JSON";
        case "numbers": return tr(" · e.g. 3, 1, 1");
        default: return "";
    }
}

// ---------------------------------------------------------------- live view
function liveState(id) {
    if (!live || !npc || live.i !== npc.i || !live.nodes) return null;
    const entry = live.nodes[id];
    return entry ? { status: entry[0], age: entry[1] } : null;
}
function applyLive() {
    if (!doc) return;
    if (reading) { applyFlowLive(); return; }
    for (const [id, element] of dom) {
        if (id === "start") continue;
        const state = liveState(id);
        element.classList.remove("run", "ok", "fail", "talks");
        const line = element.querySelector(".live");
        if (line) line.textContent = "";
        if (!state) continue;
        if (state.status === 0) {
            element.classList.add("run");
            if (line && live.leaf && !childrenOf(id).length) { line.textContent = live.leaf; element.classList.add("talks"); }
        } else if (state.age <= 8) {
            element.classList.add(state.status === 1 ? "ok" : "fail");
            element.style.setProperty("--fade", String(Math.max(0.15, 1 - state.age / 8)));
        }
    }
}
function renderLiveBar() {
    const on = live && npc && live.i === npc.i;
    $("#live-dot").classList.toggle("on", !!(on && live.alive));
    $("#live-path").textContent = !npc ? tr("Choose a character to see what it does.") : !on ? "" : !live.alive ? tr("Dead, will be back soon.") : tr("Now: ") + (L.path(live.path) || L.value(live.activity));
    $("#stale").classList.toggle("hidden", !(on && live.stale && doc && doc.kind === "npc" && String(doc.key) === String(npc.i)));
}
function renderBoard() {
    const list = $("#board");
    if (list.closest(".tab-page").classList.contains("hidden")) return;
    list.textContent = "";
    if (!live || !npc || live.i !== npc.i) { list.append(el("div", "muted", tr("Choose a character."))); return; }
    for (const [key, value] of live.board || []) {
        const row = el("div", "item");
        row.append(el("span", "name", key), el("span", "meta", value));
        const human = L.value(key);
        row.title = `${human === key ? key : human + " (" + key + ")"} = ${value}`;
        row.addEventListener("click", () => { $("#bb-key").value = key; $("#bb-value").value = value; $("#bb-value").focus(); });
        list.append(row);
    }
}

// ---------------------------------------------------------------- left panel
// Rows are kept per NPC and only updated (the list refreshes every second; a rebuilt row would swallow a click).
const npcRows = new Map();
function renderNpcList() {
    const list = $("#npc-list");
    const query = $("#npc-filter").value.trim().toLowerCase();
    const shown = npcs.filter(item => !query || (item.name + " " + item.label + " " + item.faction).toLowerCase().includes(query))
        .sort((a, b) => a.d === null ? a.name.localeCompare(b.name) : a.d - b.d);
    const keep = new Set(shown.map(item => item.i));
    for (const [index, row] of npcRows) if (!keep.has(index)) { row.remove(); npcRows.delete(index); }
    shown.forEach((item, position) => {
        let row = npcRows.get(item.i);
        if (!row) {
            row = el("div", "item");
            row.append(el("span", "dot"), el("span", "name"), el("span", "meta"), el("span", "sub"));
            row.addEventListener("click", () => chooseNpc(item.i));
            npcRows.set(item.i, row);
        }
        row.className = "item" + (npc && npc.i === item.i ? " selected" : "") + (item.alive ? "" : " dead");
        row.children[0].style.background = item.color;
        row.children[1].textContent = item.name;
        row.children[2].textContent = item.d === null ? "" : `${Math.round(item.d)} m`;
        row.children[3].textContent = [item.label, item.alive ? L.value(item.activity) : tr("dead")].filter(Boolean).join(", ") + (item.mode ? " *" : "");
        row.title = `${item.name}, ${item.label}` + (item.mode ? `\n${item.mode}` : "");
        if (list.children[position] !== row) list.insertBefore(row, list.children[position] || null);
    });
    $("#game-time").textContent = lastTime ? tr("Game time ") + lastTime : "";
    $("#st-npcs").textContent = `NPC: ${npcs.filter(item => item.alive).length}/${npcs.length}`;
}
let lastTime = "";
let cardFor = null;
function renderCard() {
    const card = $("#npc-card");
    if (!npc) { card.textContent = tr("Choose a character."); cardFor = null; return; }
    if (cardFor === npc.i) { updateCardValues(); return; }
    cardFor = npc.i;
    card.textContent = "";
    const kv = el("div", "kv");
    kv.dataset.kv = "1";
    card.append(kv);

    card.append(el("h3", "", tr("Behaviour")));
    const select = el("select");
    select.append(new Option(npc.custom ? tr`${npc.mode || tr("own tree")} (choose to return to the usual one)` : tr("usual for this character"), ""));
    if (npc.custom) select.append(new Option(tr("usual for this character"), "@reset"));
    for (const tree of catalog?.trees || []) if (!tree.params.length || tree.params.every(p => (npc.params || []).includes(p))) select.append(new Option(tr("only: ") + tree.name, tree.name));
    if (npc.custom) select.options[0].textContent = npc.mode || tr("own tree");
    select.addEventListener("change", async () => {
        const value = select.value;
        if (!value) return;
        if (!(await confirmDiscard())) { select.value = ""; return; }
        markDirty(false);
        if (value === "@reset") send("bte.act", { npc: npc.i, act: "reset" }); else send("bte.mode", { npc: npc.i, tree: value });
    });
    card.append(select);

    card.append(el("h3", "", tr("Needs")));
    for (const [need, value] of Object.entries(npc.needs || {})) {
        const row = el("div", "need");
        const slider = el("input");
        slider.type = "range"; slider.min = "0"; slider.max = "1"; slider.step = "0.01"; slider.value = String(value);
        slider.dataset.need = need;
        const number = el("span", "", percent(value));
        slider.addEventListener("input", () => { number.textContent = percent(slider.value); });
        slider.addEventListener("change", () => { send("bte.need", { npc: npc.i, need, value: Number(slider.value) }); slider.blur(); });
        row.append(el("span", "", L.value(need)), slider, number);
        card.append(row);
    }

    card.append(el("h3", "", tr("Do with the character")));
    const buttons = el("div", "buttons");
    const button = (text, handler, cls) => { const b = el("button", cls || "", text); b.addEventListener("click", handler); buttons.append(b); };
    button(tr("Move to the middle of the view"), () => game("npcbCamPlace", "bring"));
    button(tr("Close the editor and stand next to it"), () => { const item = selectedItem(); if (item) game("npcbCamLand", item.x, item.y, item.z); });
    button(tr("Kill"), () => send("bte.act", { npc: npc.i, act: "kill" }), "danger");
    button(tr("Remove from the world"), async () => {
        const { i, name } = npc;
        if (await ask(tr`Remove the character ${name} from the world?`, [tr("Remove"), tr("Cancel")]) !== tr("Remove")) return;
        send("bte.act", { npc: i, act: "remove" });
        closeDoc();
    }, "danger");
    card.append(buttons);

    card.append(el("h3", "", tr("Behaviours, the most important first")), el("div", "muted", (npc.modules || []).join(", ") || tr("none")));
    updateCardValues();
}
function percent(value) { return Math.round(Number(value) * 100) + "%"; }
function updateCardValues() {
    const kv = $("#npc-card [data-kv]");
    if (!kv || !npc) return;
    kv.textContent = "";
    const pairs = [[tr("Profession"), npc.label], [tr("Health"), npc.health], [tr("Occupation"), L.value(npc.activity)], [tr("Distance"), npc.d === null ? "" : `${Math.round(npc.d)} m`]];
    for (const [k, v] of pairs) kv.append(el("span", "", k), el("span", "", v));
    for (const slider of document.querySelectorAll("#npc-card [data-need]")) {
        if (slider === document.activeElement) continue;
        const value = npc.needs?.[slider.dataset.need];
        if (value !== undefined) { slider.value = String(value); slider.nextElementSibling.textContent = percent(value); }
    }
}
function renderTreeList() {
    const list = $("#tree-list");
    const query = $("#tree-filter").value.trim().toLowerCase();
    list.textContent = "";
    let file = null;
    const trees = (catalog?.trees || []).filter(tree => !query || (tree.name + " " + tree.file).toLowerCase().includes(query))
        .sort((a, b) => (a.file || "").localeCompare(b.file || "") || a.name.localeCompare(b.name));
    for (const tree of trees) {
        if (tree.file !== file) { file = tree.file; list.append(el("div", "group", file || "?")); }
        const row = el("div", "item" + (doc && doc.kind === "tree" && doc.key === tree.name ? " selected" : ""));
        const dot = el("span", "dot");
        dot.style.background = "#8a63b8";
        row.append(dot, el("span", "name", tree.name), el("span", "meta", String(tree.nodes)));
        row.addEventListener("click", () => openTree(tree.name));
        list.append(row);
    }
}
function switchTab(side, name) {
    const panel = side === "left" ? $("#left") : $("#right");
    for (const tab of panel.querySelectorAll(".tab")) tab.classList.toggle("active", tab.dataset.tab === name);
    for (const page of panel.querySelectorAll(".tab-page")) page.classList.toggle("hidden", page.dataset.page !== name);
    if (side === "left") {
        placing.stop();
        if (name === "build") build.open();
    }
    if (name === "board") renderBoard();
    if (name === "schema" && doc) { measure(); renderWires(); }
}
for (const side of ["left", "right"])
    for (const tab of document.querySelectorAll(`#${side} .tab`)) tab.addEventListener("click", () => switchTab(side, tab.dataset.tab));

// ---------------------------------------------------------------- commands
async function confirmDiscard() {
    if (!doc || !doc.dirty) return true;
    return await ask(tr("You have unsaved changes in this tree. Discard them?"), [tr("Discard"), tr("Cancel")]) === tr("Discard");
}
async function openNpc(index) { if (await confirmDiscard()) send("bte.open", { kind: "npc", npc: index }); }
// A click on a character (in the world or on the list): the camera goes there and its diagram opens next to it.
async function chooseNpc(index) {
    const item = npcs.find(n => n.i === index);
    if (!item) return;
    if (doc && doc.kind === "npc" && String(doc.key) === String(index)) { cameraTo(item); return; }
    if (doc && doc.kind === "tree" && !npc) { send("bte.select", { npc: index }); cameraTo(item); return; }
    if (!(await confirmDiscard())) return;
    send("bte.open", { kind: "npc", npc: index });
    cameraTo(item);
}
async function openTree(name) { if (await confirmDiscard()) send("bte.open", { kind: "tree", name }); }

async function closeDoc() {
    if (!(await confirmDiscard())) return;
    doc = null; npc = null; live = null; cardFor = null;
    selected = new Set(); selectedWire = null;
    send("bte.select", { npc: null });
    setDocOpen(false);
    hidePalette();
    renderInspector();
    renderNpcList();
    renderTreeList();
    syncNpcs();
}
function setDocOpen(on) {
    $("#right").classList.toggle("hidden", !on);
    document.body.classList.toggle("doc", on);
    if (!on) setFull(false);
    syncScene();
}
function setFull(on) {
    if (document.body.classList.contains("full") === on) return;
    document.body.classList.toggle("full", on);
    $("#full").textContent = on ? tr("Restore") : tr("Maximise");
    syncScene();
    if (doc) frameStart();
}

function currentRoot() {
    const root = rootNode();
    if (!root) { toast(tr("Join Start with the first node: drag from its output."), "err"); return null; }
    const loose = doc.nodes.size - connectedSet().size;
    if (loose > 0) toast(tr`Skipped nodes without a link to Start: ${loose}.`);
    return serialize(root);
}
function apply() {
    if (!doc) return;
    if (!npc) { toast(tr("First click a character in the world or on the list."), "err"); return; }
    const root = currentRoot();
    if (root) send("bte.apply", { kind: doc.kind, key: doc.kind === "npc" ? String(doc.key) : doc.key, npc: doc.kind === "npc" ? Number(doc.key) : npc.i, root });
}
function check() {
    if (!doc) return;
    const root = currentRoot();
    if (root) send("bte.check", { root, npc: npc ? npc.i : undefined });
}
async function save() {
    if (!doc) return;
    const root = currentRoot();
    if (!root) return;
    let name = doc.kind === "tree" && doc.key ? doc.key : null;
    if (!name) {
        name = await ask(tr("Name of the tree (e.g. wolf.custom). New trees go to behaviors/trees/editor.json."), [tr("Save"), tr("Cancel")], doc.kind === "npc" ? "npc." + (npc ? npc.name.toLowerCase().replace(/[^a-z0-9]+/g, "-") : "custom") : "");
        if (!name || name === tr("Cancel")) return;
    }
    pendingSave = name;
    send("bte.save", { name, root });
}
let pendingSave = null;

on("bte.init", message => {
    catalog = message;
    types.clear();
    for (const type of message.types) types.set(type.name, type);
    for (const [key, values] of Object.entries(message.suggest || {})) {
        let list = document.getElementById("dl-" + key);
        if (!list) { list = el("datalist"); list.id = "dl-" + key; document.body.append(list); }
        list.textContent = "";
        for (const value of values) list.append(new Option(value));
    }
    const people = $("#spawn-who");
    const previous = people.value;
    people.textContent = "";
    for (const person of message.characters) people.append(new Option(person.label, person.id));
    if (previous) people.value = previous;
    mobs.init(message.mobs);
    renderTreeList();
    if (doc) renderAll();
    if (npc) { cardFor = null; renderCard(); }
});
on("bte.mobs", message => mobs.update(message.list || []));
on("bte.built", message => build.update(message.list || []));
on("bte.npcs", message => {
    npcs = message.list || [];
    lastTime = message.time || "";
    lastListAt = Date.now();
    renderNpcList();
    syncNpcs();
    followSpawned();
});
on("bte.npc", message => {
    const changed = !npc || npc.i !== message.i || npc.custom !== message.custom || npc.mode !== message.mode;
    npc = message;
    if (changed) cardFor = null;
    renderCard();
    renderNpcList();
    renderLiveBar();
    renderHeader();
    syncNpcs();
    followSpawned();
});
on("bte.doc", message => { loadDoc(message); renderTreeList(); });
on("bte.live", message => {
    live = message;
    applyLive();
    if (drag && drag.kind === "connect") renderWires({ from: pinOut(drag.from), to: drag.to });
    else if (!palette.connectFrom) renderWires();
    renderLiveBar();
    renderBoard();
});
on("bte.result", message => {
    toast(message.text, message.ok ? "ok" : "err");
    errorNode = message.ok ? null : message.node || null;
    if (doc) {
        if (!reading) for (const [id, element] of dom) element.classList.toggle("error", id === errorNode);
        if (errorNode && doc.nodes.has(errorNode)) { setSelection([errorNode]); focusNode(errorNode); }
    }
    if (!message.ok) return;
    if (message.op === "bte.apply" && doc && doc.kind === "npc") { doc.custom = true; markDirty(false); renderHeader(); }
    if (message.op === "bte.save" && doc && pendingSave) {
        doc.kind = "tree";
        doc.key = pendingSave;
        doc.title = pendingSave;
        pendingSave = null;
        markDirty(false);
        renderHeader();
    }
});
on("bte.reloaded", message => {
    toast(message.text, message.ok ? "ok" : "err");
    renderTreeList();
    if (message.ok && doc && doc.kind === "tree" && doc.key && !doc.dirty) send("bte.open", { kind: "tree", name: doc.key });
});

$("#apply").addEventListener("click", apply);
$("#check").addEventListener("click", check);
$("#save").addEventListener("click", save);
$("#undo").addEventListener("click", undo);
$("#redo").addEventListener("click", redo);
$("#layout").addEventListener("click", () => autoLayout(true));
$("#frame").addEventListener("click", () => frameAll(undefined, reading ? 0.4 : 0.2));
$("#full").addEventListener("click", () => setFull(!document.body.classList.contains("full")));
$("#doc-close").addEventListener("click", closeDoc);
$("#doc-back").addEventListener("click", () => { if (npc) openNpc(npc.i); });
$("#mode-read").addEventListener("click", () => setReading(true));
$("#mode-edit").addEventListener("click", () => setReading(false));
$("#to-active").addEventListener("click", showActive);
$("#fold").addEventListener("click", foldAll);
$("#add").addEventListener("click", () => {
    const box = canvas.getBoundingClientRect();
    showPalette(box.left + box.width / 3, box.top + box.height / 4, null);
});
$("#follow").addEventListener("click", () => {
    const item = selectedItem();
    if (following) game("npcbCamFree"); else if (item) cameraTo(item);
});
function setLeft(on) {
    $("#left").classList.toggle("hidden", !on);
    $("#left-open").classList.toggle("on", on);
    syncScene();
}
$("#left-toggle").addEventListener("click", () => setLeft(false));
$("#left-open").addEventListener("click", () => setLeft($("#left").classList.contains("hidden")));
function spawnBox(on) { $("#spawn-box").classList.toggle("hidden", !on); $("#spawn-open").classList.toggle("hidden", on); }
$("#spawn-open").addEventListener("click", () => spawnBox(true));
$("#spawn-cancel").addEventListener("click", () => spawnBox(false));
$("#close").addEventListener("click", () => hideEditor());
$("#reload-doc").addEventListener("click", () => { if (npc) openNpc(npc.i); });
$("#spawn").addEventListener("click", async () => {
    if (!(await confirmDiscard())) return;
    game("npcbCamPlace", "spawn");
});
$("#npc-filter").addEventListener("input", renderNpcList);
$("#tree-filter").addEventListener("input", renderTreeList);
$("#tree-new").addEventListener("click", async () => { if (await confirmDiscard()) { newTreeDoc(); renderTreeList(); } });
$("#bb-set").addEventListener("click", () => {
    if (!npc || !$("#bb-key").value.trim()) return;
    const text = $("#bb-value").value.trim();
    send("bte.bb", { npc: npc.i, key: $("#bb-key").value.trim(), value: text === "" ? null : loose(text) });
});
for (const time of ["06:00", "09:00", "12:00", "15:00", "18:00", "21:00", "23:00", "03:00"]) {
    const button = el("button", "", time);
    button.addEventListener("click", () => send("bte.time", { time }));
    $("#times").append(button);
}

// ---------------------------------------------------------------- keyboard
document.addEventListener("keydown", event => {
    if (!visible) return;
    const typing = event.target.closest && event.target.closest("input, textarea, select");
    const key = event.key;
    if (key === "F4") { event.preventDefault(); hideEditor(); return; }
    if (key === "Escape" && placing.mode && !typing && $("#modal").classList.contains("hidden")) { event.preventDefault(); (placing.isOwner(build.owner) ? build : mobs).escape(); return; }
    if (!typing && $("#modal").classList.contains("hidden") && (placing.key(event) || (isBuilding() && build.key(event)))) { event.preventDefault(); return; }
    if (key === "Escape") {
        event.preventDefault();
        if (!$("#palette").classList.contains("hidden")) hidePalette();
        else if (!$("#modal").classList.contains("hidden")) return;
        else if (typing) event.target.blur();
        else if (document.body.classList.contains("full")) setFull(false);
        else if (selected.size || selectedWire) setSelection([]);
        else if (doc) closeDoc();
        else hideEditor();
        return;
    }
    if (event.ctrlKey && key === "Enter") { event.preventDefault(); if (typing) event.target.blur(); apply(); return; }
    if (event.ctrlKey && (key === "s" || key === "S")) { event.preventDefault(); if (typing) event.target.blur(); save(); return; }
    if (typing || !doc) return;
    if (key === "Tab") { event.preventDefault(); setReading(!reading); return; }
    if (reading) {
        if (event.ctrlKey && (key === "z" || key === "Z")) { event.preventDefault(); if (event.shiftKey) redo(); else undo(); }
        else if (event.ctrlKey && (key === "y" || key === "Y")) { event.preventDefault(); redo(); }
        else if (!event.ctrlKey && (key === "f" || key === "F")) frameAll(undefined, 0.4);
        else if (!event.ctrlKey && (key === "a" || key === "A")) showActive();
        return;
    }
    if (key === "Delete" || key === "Backspace") { event.preventDefault(); deleteSelection(); }
    else if (event.ctrlKey && (key === "z" || key === "Z")) { event.preventDefault(); if (event.shiftKey) redo(); else undo(); }
    else if (event.ctrlKey && (key === "y" || key === "Y")) { event.preventDefault(); redo(); }
    else if (event.ctrlKey && (key === "c" || key === "C")) { event.preventDefault(); copySelection(); }
    else if (event.ctrlKey && (key === "v" || key === "V")) { event.preventDefault(); paste((at => toWorld(at.x, at.y))(mouseOnCanvas())); }
    else if (event.ctrlKey && (key === "d" || key === "D")) { event.preventDefault(); duplicate(); }
    else if (event.ctrlKey && (key === "a" || key === "A")) { event.preventDefault(); setSelection([...doc.nodes.keys()]); }
    else if (key === " ") { event.preventDefault(); const at = mouseOnCanvas(); showPalette(at.x, at.y, null); }
    else if (key === "f" || key === "F") frameAll(selected.size ? [...selected] : undefined);
    else if (key === "l" || key === "L") autoLayout(true);
});

// ---------------------------------------------------------------- toasts and modal
function toast(text, kind) {
    const box = el("div", "toast " + (kind || ""), text);
    $("#toasts").append(box);
    setTimeout(() => box.remove(), kind === "err" ? 9000 : 4500);
    while ($("#toasts").children.length > 5) $("#toasts").firstChild.remove();
}
function ask(text, buttons, input) {
    return new Promise(resolve => {
        const modal = $("#modal"), field = $("#modal-input"), row = $("#modal-buttons");
        $("#modal-text").textContent = text;
        field.classList.toggle("hidden", input === undefined);
        field.value = input || "";
        row.textContent = "";
        const finish = value => { modal.classList.add("hidden"); syncInput(); resolve(value); };
        buttons.forEach((label, index) => {
            const button = el("button", index === 0 ? "primary" : "", label);
            button.addEventListener("click", () => finish(index === 0 && input !== undefined ? field.value.trim() : label));
            row.append(button);
        });
        field.onkeydown = event => {
            if (event.key === "Enter") finish(field.value.trim());
            if (event.key === "Escape") finish(null);
        };
        modal.classList.remove("hidden");
        syncInput();
        setTimeout(() => (input !== undefined ? field : row.firstChild).focus(), 0);
    });
}

// ---------------------------------------------------------------- game camera (Squirrel: npc/camera)
const scene = $("#scene");
let following = false;      // the camera follows the chosen character
let followed = null;        // index of that character; null: the camera went to a place
let followNew = false;      // { before } after creating a character: go there once the server sends it
let lastListAt = 0;
let sentNpcs = "", sentId = null, sentScene = "", sentInput = "";
let gameCall = null;
function game(name, ...args) { if (gameCall) gameCall(name, ...args); }
function selectedItem() { return npc ? npcs.find(item => item.i === npc.i) || null : null; }
function flyTo(place, id = -1) {
    followed = null;
    game("npcbCamFollow", id, place.x || 0, place.y || 0, place.z || 0);
}
function cameraTo(item) {
    flyTo(item, item.id ?? -1);
    followed = item.i;
}
const placing = window.BTE_PLACING({ game, changed: () => { renderFollow(); mobs.showPoint(); } });
const mobs = window.BTE_MOBS({ el, send, game, placing, flyTo, ask, toast });
const build = window.BTE_BUILD({ el, send, placing, flyTo, ask, toast });
const isBuilding = () => !$('[data-page="build"]').classList.contains("hidden");
function followSpawned() {
    const item = selectedItem();
    if (followNew === false || !npc || npc.i === followNew.before || !item || item.id == null) return;
    followNew = false;
    cameraTo(item);
}
function syncNpcs() {
    const item = selectedItem(), id = item && item.id != null ? item.id : -1;
    const text = npcs.filter(n => n.id != null).map(n => n.id).join(",") + "|" + id;
    if (text !== sentNpcs) {
        sentNpcs = text;
        game("npcbCamNpcs", text.split("|")[0], id);
        // A respawned character has a new id: the camera keeps following it.
        if (following && item && item.i === followed && item.i === sentId?.i && id !== sentId.id && id >= 0) cameraTo(item);
    }
    // The game knows the place of a character only when it is near; until then the camera goes by the server.
    if (following && item && item.i === followed) game("npcbCamKnown", item.x || 0, item.y || 0, item.z || 0);
    sentId = item ? { i: item.i, id } : null;
    renderFollow();
}
function renderFollow() {
    $("#follow").classList.toggle("hidden", !npc);
    if (npc) $("#follow").textContent = following ? tr("Release the camera") : tr("Camera on: ") + npc.name;
    $("#hint").textContent = placing.mode === "follow" ? tr("Click: place. Hold and drag or the wheel: turn. Page Up / Down: height. Right button: camera. Esc ends it.")
        : placing.mode === "hold" ? tr("Drag the ring or use the wheel to turn it. Page Up / Down: height. Ctrl + wheel: zoom. Esc: done.") : !doc ? tr("Click an NPC to open its tree. Camera: W S A D, E/Q, Shift; turn by dragging, the wheel zooms.")
        : following ? tr("The camera follows: ") + (npc ? npc.name : "") : tr("Free camera");
}
// Which part of the screen is uncovered: the camera keeps the chosen character there.
function syncScene() {
    renderFollow();
    const full = document.body.classList.contains("full"), left = $("#left"), right = $("#right");
    const l = full || left.classList.contains("hidden") ? 0 : left.getBoundingClientRect().right / window.innerWidth;
    const r = full || right.classList.contains("hidden") ? 1 : right.getBoundingClientRect().left / window.innerWidth;
    const t = $("#topbar").getBoundingClientRect().bottom / window.innerHeight, b = $("#status").getBoundingClientRect().top / window.innerHeight;
    const text = [l, t, r, b].map(side => side.toFixed(4)).join(",");
    if (text === sentScene || !visible) return;
    sentScene = text;
    game("npcbCamScene", l, t, r, b);
}

const CAMERA_KEYS = { KeyW: 1, KeyS: 2, KeyA: 4, KeyD: 8, KeyE: 16, KeyQ: 32, ShiftLeft: 64, ShiftRight: 64, ArrowLeft: 128, ArrowRight: 256 };
const heldKeys = new Set();
function isTyping() {
    const active = document.activeElement;
    return !!(active && active.matches("input:not([type=range]):not([type=checkbox]), textarea, select")) || !$("#modal").classList.contains("hidden");
}
function syncInput() {
    const typing = isTyping();
    let mask = 0;
    if (!typing) for (const code of heldKeys) mask |= CAMERA_KEYS[code];
    const text = mask + "," + typing;
    if (text === sentInput) return;
    sentInput = text;
    game("npcbCamInput", mask, typing ? 1 : 0);
}
document.addEventListener("keydown", event => {
    if (event.ctrlKey || event.altKey) heldKeys.clear();
    else if (CAMERA_KEYS[event.code]) heldKeys.add(event.code);
    syncInput();
}, true);
document.addEventListener("keyup", event => { heldKeys.delete(event.code); syncInput(); }, true);
document.addEventListener("focusin", syncInput);
document.addEventListener("focusout", () => setTimeout(syncInput, 0));
window.addEventListener("blur", () => { heldKeys.clear(); syncInput(); });

let turn = null, turnX = 0, turnY = 0, turnQueued = false, hoverAt = 0, hovering = false;
scene.addEventListener("contextmenu", event => event.preventDefault());
scene.addEventListener("mousedown", event => {
    if (document.activeElement && document.activeElement !== document.body) document.activeElement.blur();
    hidePalette();
    if (placing.down(event)) { event.preventDefault(); return; }
    turn = { x: event.clientX, y: event.clientY, moved: false, button: event.button };
    event.preventDefault();
});
window.addEventListener("mousemove", event => {
    if (placing.isGrabbed) { placing.move(event); return; }
    if (turn) {
        if (!event.buttons) { endTurn(); return; }
        const dx = event.clientX - turn.x, dy = event.clientY - turn.y;
        if (!turn.moved && Math.abs(dx) + Math.abs(dy) < 5) return;
        turn.moved = true;
        showTip(null);
        scene.classList.add("turning");
        turn.x = event.clientX; turn.y = event.clientY;
        turnX += dx; turnY += dy;
        if (turnQueued) return;
        turnQueued = true;
        requestAnimationFrame(() => { turnQueued = false; game("npcbCamLook", turnX, turnY); turnX = turnY = 0; });
        return;
    }
    const over = event.target === scene;
    if (!over) { if (hovering) { hovering = false; showTip(null); game("npcbCamHover", -1, -1); } return; }
    if (placing.move(event)) { showTip(null); return; }
    placeTip(event.clientX, event.clientY);
    if (performance.now() - hoverAt < 60) return;
    hoverAt = performance.now();
    hovering = true;
    game("npcbCamHover", event.clientX / window.innerWidth, event.clientY / window.innerHeight);
});
// The caption of the character under the cursor: one label of the page instead of 3D texts above every NPC (npc/overlay).
const tip = $("#tip");
function placeTip(x, y) { tip.style.left = x + 14 + "px"; tip.style.top = y + 18 + "px"; }
function showTip(item) {
    tip.classList.toggle("hidden", !item);
    if (item) tip.textContent = `${item.name}  |  ${item.label}, ${item.alive ? L.value(item.activity) : tr("dead")}`;
}
window.bteHover = id => showTip(hovering ? npcs.find(n => n.id === Number(id)) : null);
function pickAt(x, y) { game("npcbCamPick", x, y); }
function pickBuilt(x, y) { if (placing.mode !== "follow") game("npcbBuiltPick", x, y); }
function endTurn() { turn = null; scene.classList.remove("turning"); }
window.addEventListener("mouseup", event => {
    if (placing.up(event) || !turn) return;
    const click = !turn.moved && turn.button === 0;
    endTurn();
    if (click) showTip(null);
    if (click) (isBuilding() ? pickBuilt : pickAt)(event.clientX / window.innerWidth, event.clientY / window.innerHeight);
});
scene.addEventListener("wheel", event => { event.preventDefault(); if (!placing.wheel(event)) game("npcbCamZoom", event.deltaY < 0 ? 1 : -1); }, { passive: false });

window.bteCamera = on => { following = !!on; renderFollow(); };
window.bteRing = on => placing.ring(on);
window.bteBuiltPick = id => build.pick(id);
window.bteScenePick = id => {
    const item = npcs.find(n => n.id === Number(id));
    if (item) chooseNpc(item.i);
};
window.bteScenePlace = (what, at) => {
    const [x, y, z, yaw] = String(at).split(",").map(Number);
    if (placing.placed(what, x, y, z, yaw)) return;
    if (what === mobs.what) { mobs.placed(x, y, z); return; }
    if (what === "spawn") {
        followNew = { before: npc ? npc.i : null };
        spawnBox(false);
        send("bte.spawn", { who: $("#spawn-who").value, blank: $("#spawn-blank").checked, x, y, z });
    } else if (npc) send("bte.act", { npc: npc.i, act: "bring", x, y, z });
};

let gripping = false;
$("#grip").addEventListener("mousedown", event => { gripping = true; event.preventDefault(); });
window.addEventListener("mousemove", event => {
    if (!gripping) return;
    if (!event.buttons) { gripping = false; return; }
    const width = clamp(100 * (window.innerWidth - event.clientX) / window.innerWidth, 30, 72);
    document.documentElement.style.setProperty("--right", width.toFixed(1) + "vw");
    syncScene();
});
window.addEventListener("mouseup", () => { gripping = false; });

// ---------------------------------------------------------------- visibility (Squirrel: npc/editor)
function setVisible(on) {
    if (visible === on) return;
    visible = on;
    document.body.classList.toggle("hidden-ui", !on);
    if (on) {
        // The camera has just started anew: remind it of characters, panels and the keyboard.
        sentNpcs = sentScene = sentInput = "";
        following = false;
        lastListAt = Date.now();
        send("bte.hello");
        syncScene();
        syncNpcs();
        syncInput();
        setTimeout(() => { applyView(); if (doc) { measure(); renderWires(); } }, 30);
    } else {
        hidePalette();
        heldKeys.clear();
        showTip(null);
        endTurn();
        send("bte.close");
    }
}
function hideEditor() {
    if (window.squirrel && typeof window.squirrel.call === "function") window.squirrel.call("npcbEditorHide");
    else setVisible(false);
}
window.bteVisible = on => setVisible(!!on);
window.addEventListener("resize", () => { syncScene(); if (doc) applyView(); });
// The server sends the list every second; silence means it reloaded the gamemode (hot reload) and does not know the editor
// is open.
setInterval(() => {
    if (!visible || Date.now() - lastListAt < 4000) return;
    lastListAt = Date.now();
    send("bte.hello");
}, 1000);

// ---------------------------------------------------------------- start
function startReal() {
    const cef = window.GothicOnlineCef;
    for (const name of SERVER_EVENTS) cef.on(name, payload => dispatch(name, payload));
    cef.on("bte.part", receivePart);
    transport = { send: (name, payload) => cef.send(name, payload) };
    gameCall = (name, ...args) => window.squirrel.call(name, ...args);
    cef.connect();
    window.squirrel.call("npcbEditorPageReady");
}
function startMock() {
    const script = document.createElement("script");
    script.src = "dev/mock-data.js";
    script.onload = () => {
        transport = createMock(window.BTE_MOCK);
        gameCall = createMockGame(window.BTE_MOCK.npcs);
        setVisible(true);
    };
    script.onerror = () => {
        document.body.classList.remove("hidden-ui");
        toast(tr("Outside the game: dev/mock-data.js is missing (run tests/GothicRoleplay.Checks)."), "err");
    };
    document.head.append(script);
}
applyView();
syncMode();
if (window.squirrel && typeof window.squirrel.call === "function" && window.GothicOnlineCef) startReal();
else startMock();

// ---------------------------------------------------------------- mock game: dots instead of characters, the camera only
// records calls
function createMockGame(list) {
    document.body.classList.add("mock");
    const spots = list.map((item, index) => {
        const spot = el("div", "mock-npc");
        const x = 0.24 + (index % 5) * 0.16, y = 0.42 + Math.floor(index / 5) * 0.2;
        Object.assign(spot.style, { left: x * 100 + "%", top: y * 100 + "%", background: item.color });
        scene.append(spot);
        return { id: item.id, x: x + 0.007, y: y + 0.03 };
    });
    window.bteGameCalls = [];
    const preview = { what: "", x: 0, z: 0, yaw: 0, mode: "" };
    return (name, ...args) => {
        window.bteGameCalls.push([name, ...args]);
        if (name === "npcbCamFollow") window.bteCamera(true);
        if (name === "npcbCamFree") window.bteCamera(false);
        if (name === "npcbCamPlace") window.bteScenePlace(args[0], "100.0,0.0,200.0");
        if (name === "npcbPlaceStart" || name === "npcbPlaceHold") Object.assign(preview, { what: args[0], yaw: Number(name === "npcbPlaceHold" ? args[5] : Math.max(0, args[2])), mode: name });
        if (name === "npcbPlaceMove" || name === "npcbPlaceGrab") Object.assign(preview, { x: args[0] * 1000, z: args[1] * 1000 });
        if (name === "npcbPlaceTurn") preview.yaw = (preview.yaw + args[0] + 360) % 360;
        if (name === "npcbPlaceDrop" || (name === "npcbPlaceTurn" && preview.mode === "npcbPlaceHold")) window.bteScenePlace(preview.what, [preview.x, 0, preview.z, preview.yaw].join());
        if (name === "npcbCamHover") {
            const over = spots.find(s => Math.abs(s.x - args[0]) < 0.02 && Math.abs(s.y - args[1]) < 0.05);
            window.bteHover(over ? String(over.id) : "-1");
        }
        if (name === "npcbCamPick") {
            const hit = spots.find(s => Math.abs(s.x - args[0]) < 0.02 && Math.abs(s.y - args[1]) < 0.05);
            if (hit) window.bteScenePick(String(hit.id));
        }
    };
}

// ---------------------------------------------------------------- mock server (browser preview without the game)
function createMock(data) {
    const state = { selected: null, doc: null, frame: 0, path: [], since: 0, mobs: [], built: [], npcs: data.npcs.map(item => ({ ...item })) };
    const reply = (name, payload) => setTimeout(() => dispatch(name, JSON.parse(JSON.stringify(payload))), 15);
    const detail = index => {
        const item = state.npcs.find(n => n.i === index);
        return item && { ...item, instance: "?", health: "150/150", activity: "work", custom: !!item.mode,
            needs: item.needs || {}, modules: item.modules || [], params: item.params || [] };
    };
    const library = Object.fromEntries((data.catalog.trees || []).map(tree => [tree.name, tree.tree]));
    const walk = (node, list) => { list.push(node); (node.children || []).forEach(child => walk(child, list)); return list; };
    function pickPath() {
        if (!state.doc) return;
        const path = [];
        const scope = state.doc.scope || {};
        let node = state.doc.root, prefix = "";
        while (node && path.length < 60) {
            path.push({ ...node, id: prefix + node.id });
            const tree = node.type === "Use" ? String(node.args.tree).startsWith("$") ? scope[String(node.args.tree).slice(1)] : node.args.tree : null;
            if (tree && library[tree]) { prefix += node.id + ">"; node = library[tree]; continue; }
            const kids = node.children || [];
            node = kids.length ? kids[node.type === "Sequence" ? kids.length - 1 : Math.floor(Math.random() * kids.length)] : null;
        }
        state.path = path;
    }
    setInterval(() => {
        if (!visible) return;
        state.frame++;
        if (state.frame % 8 === 1) pickPath();
        if (state.frame % 4 === 0) reply("bte.npcs", { list: state.npcs, time: "07:" + String(30 + state.frame % 30).padStart(2, "0") });
        if (state.selected === null || !state.doc) return;
        const nodes = {};
        const all = walk(state.doc.root, []);
        for (const node of all) if (Math.random() < 0.25) nodes[node.id] = [Math.random() < 0.7 ? 1 : 2, Math.floor(Math.random() * 6)];
        for (const node of state.path) nodes[node.id] = [0, 0];
        const leaf = state.path[state.path.length - 1];
        reply("bte.live", {
            i: state.selected, alive: true, nodes, path: state.path.slice(1).map(n => n.name || n.args?.tree || n.type).join(" › "),
            leaf: leaf ? leaf.type + " " + JSON.stringify(leaf.args) : "", activity: "work", hosted: false, health: "150/150",
            board: [["activity", "work"], ["health", "1"], ["need.hunger", "0.31"], ["need.fatigue", "0.22"], ["spot", "(12750, 1800, -16600)"], ["player", "player 0"], ["player.distance", "620"], ["player.attitude", "neutral"], ["player.armed", "False"]], world: { night: "False", time: "07:30" }, stale: false,
        });
    }, 300);
    return {
        send(name, payload) {
            if (name === "bte.part") { mockPart(payload); return; }
            handle(name, payload);
        },
    };
    function mockPart(part) {
        state.parts = state.parts || new Map();
        let entry = state.parts.get(part.s);
        if (!entry) state.parts.set(part.s, entry = { data: [], count: 0 });
        entry.data[part.i] = part.d;
        if (++entry.count === part.n) { state.parts.delete(part.s); handle(part.name, JSON.parse(entry.data.join(""))); }
    }
    function handle(name, payload) {
        switch (name) {
            case "bte.hello":
                reply("bte.init", data.catalog);
                reply("bte.npcs", { list: state.npcs, time: "07:30" });
                reply("bte.mobs", { list: state.mobs });
                reply("bte.built", { list: state.built });
                if (state.selected !== null) reply("bte.npc", detail(state.selected));
                break;
            case "bte.select":
                if (payload.npc == null) { state.selected = null; state.doc = null; break; }
                state.selected = payload.npc; reply("bte.npc", detail(payload.npc)); break;
            case "bte.pick": state.selected = state.npcs[0].i; reply("bte.npc", detail(state.selected)); break;
            case "bte.open": {
                let message = null;
                if (payload.kind === "tree") message = data.trees[payload.name] && { kind: "tree", key: payload.name, title: payload.name, file: data.trees[payload.name].file, scope: (state.npcs.find(n => n.i === state.selected) || {}).scope, root: data.trees[payload.name].root };
                if (payload.kind === "npc") {
                    const item = state.npcs.find(n => n.i === payload.npc);
                    state.selected = payload.npc;
                    reply("bte.npc", detail(payload.npc));
                    message = item && { kind: "npc", key: item.i, scope: item.scope, title: `${item.name} — ${item.mode || tr("behaviours of the character")}`, root: item.custom || data.npcRoots[item.key] };
                }
                if (message) { state.doc = message; reply("bte.doc", message); }
                else reply("bte.result", { op: name, ok: false, text: tr("Missing in the preview data.") });
                break;
            }
            case "bte.apply": {
                const item = state.npcs.find(n => n.i === payload.npc);
                if (item) { item.custom = payload.root; item.mode = payload.kind === "tree" ? "test: " + payload.key : tr("own tree"); state.selected = item.i; }
                state.doc = { root: payload.root };
                reply("bte.npc", detail(payload.npc));
                reply("bte.result", { op: name, ok: true, text: tr`(preview) ${item ? item.name : "NPC"} follows the new tree.` });
                break;
            }
            case "bte.check": reply("bte.result", { op: name, ok: true, text: tr("(preview) The server would check the tree.") }); break;
            case "bte.save": reply("bte.result", { op: name, ok: true, text: tr`(preview) Saved ${payload.name}.` }); break;
            case "bte.mob.save": {
                const kind = data.catalog.mobs.kinds.find(item => item.id === payload.who);
                const old = state.mobs.find(item => item.id === payload.id);
                const id = old?.id ?? payload.who.slice(4) + "-" + (state.mobs.length + 1);
                const group = { ...old, d: 12, ...payload, id, title: payload.name || kind.name, alive: payload.count, returnsIn: null, color: "#ff8c5a" };
                state.mobs = [...state.mobs.filter(item => item !== old), group];
                reply("bte.mobs", { list: state.mobs });
                reply("bte.result", { op: name, ok: true, text: tr("(preview) ") + id });
                break;
            }
            case "bte.mob.remove": state.mobs = state.mobs.filter(item => item.id !== payload.id); reply("bte.mobs", { list: state.mobs }); break;
            case "bte.build.save": {
                const id = payload.id ?? payload.model.replace(/\.\w+$/, "").toLowerCase() + "-" + (state.built.length + 1);
                state.built = [...state.built.filter(item => item.id !== id), { ...payload, id }];
                reply("bte.built", { list: state.built });
                reply("bte.result", { op: name, ok: true, text: tr("(preview) ") + id });
                break;
            }
            case "bte.build.remove": state.built = state.built.filter(item => item.id !== payload.id); reply("bte.built", { list: state.built }); break;
            case "bte.spawn": {
                const item = { i: 100 + state.npcs.length, id: 200 + state.npcs.length, x: payload.x, y: payload.y, z: payload.z, activity: "free", name: payload.who, label: tr("Copy"), faction: "?", alive: true, hosted: false, d: 3.5,
                    mode: payload.blank ? tr("own tree") : null, color: "#e6e6e6", key: payload.who, path: "" };
                if (payload.blank) item.custom = { id: "n0", type: "Selector", name: tr("root"), args: { abort: "LowerPriority" }, children: [
                    { id: "n1", type: "Sequence", name: tr("looks around"), args: {}, children: [
                        { id: "n2", type: "Wander", args: { radius: 300 }, children: [] }, { id: "n3", type: "Wait", args: { seconds: [2, 4] }, children: [] }] }] };
                state.npcs.push(item);
                handle("bte.open", { kind: "npc", npc: item.i });
                reply("bte.result", { op: name, ok: true, text: tr("(preview) Created ") + item.name });
                break;
            }
            default: reply("bte.result", { op: name, ok: true, text: tr("(preview) ") + name + " " + JSON.stringify(payload) });
        }
    }
}
})();
