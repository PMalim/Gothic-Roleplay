// Readable names for the tree editor. JSON files and the server keep technical names (Sequence, abort…); here is only what
// people see. What is missing here (a new node in C#) shows under its technical name.
(() => {
"use strict";
const NODES = {
    Use: tr("Subtree"), Parallel: tr("Parallel"), RandomSelector: tr("Random selector"), RandomSequence: tr("Random sequence"),
    Selector: tr("Selector"), Sequence: tr("Sequence"), WeightedRandom: tr("Weighted draw"),
    Chance: tr("Chance"), Cooldown: tr("Cooldown"), Failer: tr("Always a failure"), Guard: tr("Constant condition"), Inverter: tr("Negation"), Once: tr("Single use"),
    Repeat: tr("Loop"), Retry: tr("Retrying"), Succeeder: tr("Always a success"), TimeLimit: tr("Time limit"),
    Option: tr("Option"), UtilitySelector: tr("Utility selector"),
    Compare: tr("Comparison"), Fail: tr("Failure"), Log: tr("Log entry"), SetValue: tr("Set a value"), Succeed: tr("Success"), Wait: tr("Wait"),
    Chase: tr("Chase"), Face: tr("Turn"), Flee: tr("Flight"), InRange: tr("In range"), MoveTo: tr("Go to"), Patrol: tr("Patrol"), Wander: tr("Walk"),
    Animate: tr("Animation"), Gesture: tr("Gesture"), Satisfy: tr("Satisfy a need"), Say: tr("Line"), UseMob: tr("Use an object"), UseItem: tr("Use a tool"), UsePlace: tr("Take a place"),
    Attack: tr("Attack"), DrawWeapon: tr("Draw a weapon"), Sheathe: tr("Sheathe the weapon"), Hosted: tr("Player nearby"), RaiseAlarm: tr("Raise the alarm"),
};
const FIELDS = {
    tree: tr("tree"), with: tr("parameters"), success: tr("success when these succeed"), failure: tr("failure when these fail"), abort: tr("interrupting"), weights: tr("weights"),
    p: tr("chance (0-1)"), seconds: tr("time (s)"), onlyAfterSuccess: tr("only after a success"), if: tr("condition"), count: tr("how many times"), untilFailure: tr("until a failure"),
    attempts: tr("how many tries"), weight: tr("weight"), considerations: tr("what it depends on"), interval: tr("score every (s)"), margin: tr("threshold of change"),
    key: tr("what (name in the memory)"), op: tr("comparison"), value: tr("value"), text: tr("text"), target: tr("target"), distance: tr("distance (cm)"), walk: tr("walks instead of running"),
    timeout: tr("time limit (s)"), from: tr("from whom"), route: tr("along the waypoints"), kind: tr("kind of place"), around: tr("around what"), radius: tr("radius (cm)"),
    enter: tr("start animation"), loop: tr("looped animation"), exit: tr("end animation"), anim: tr("animation"), need: tr("need"), rate: tr("decrease per second"),
    until: tr("ends below"), lines: tr("lines"), about: tr("about whom"), scheme: tr("kind of object"), state: tr("state"), role: tr("assigned place"), id: tr("certain place"),
    within: tr("no further than (cm)"), mode: tr("kind of weapon"), item: tr("item"),
};
const OPTIONS = {
    One: tr("one"), All: tr("all"), None: tr("does not interrupt"), Self: tr("when the condition no longer fits"), LowerPriority: tr("the more important interrupts the less important"),
    exists: tr("is there"), missing: tr("is missing"), "==": tr("equal to"), "!=": tr("different from"), "<": tr("less than"), "<=": tr("at most"), ">": tr("greater than"), ">=": tr("at least"),
    Fists: tr("fists"), OneHandedSword: tr("one-handed weapon"), TwoHandedSword: tr("two-handed weapon"), Bow: tr("bow"), Crossbow: tr("crossbow"),
    true: tr("yes"), false: tr("no"),
};
const VALUES = {
    enemy: tr("enemy"), danger: tr("danger"), threat: tr("threat"), prey: tr("prey"), friend: tr("one of its own"), player: tr("player"), attacker: tr("attacker"),
    here: tr("this place"), home: tr("home"), "global:alarm": tr("place of the alarm"), health: tr("health"), armed: tr("weapon in hand"), activity: tr("occupation"), kill: tr("hunted down"), spot: tr("place"),
    "player.armed": tr("the player has a weapon"), "player.attitude": tr("attitude to the player"), "player.guild": tr("guild of the player"), talk: tr("speaker"),
    hostile: tr("hostile"), cold: tr("distrustful"), neutral: tr("neutral"), attack: tr("fight"), cook: tr("cooking"), chores: tr("farmyard"), bed: tr("bed"), seat: tr("place to sit"), "farm-stove": tr("kitchen stove"),
    ITMI_RAKE: tr("rake"), ITMI_BROOM: tr("broom"), BEDHIGH: tr("bed"), CHAIR: tr("chair"), THRONE: tr("armchair"), STOVE: tr("stove"),
    "farm-row": tr("vegetable beds"), "farm-sweep": tr("farmyard"), "farm-kitchen": tr("kitchen"), "farm-herbs": tr("herbs"), "farm-yard": tr("yard"), "farm-fire": tr("campfire by the mill"),
    "need.hunger": tr("hunger"), "need.fatigue": tr("tiredness"), hunger: tr("hunger"), fatigue: tr("tiredness"), hosted: tr("player nearby"), bed: tr("bed"), fire: tr("campfire"), "global.alarm.by": tr("who raised the alarm"),
    "global.alarm": tr("alarm"), "global.night": tr("night"), "global.hour": tr("hour"),
    work: tr("work"), post: tr("guard post"), patrol: tr("patrol"), sleep: tr("sleep"), eat: tr("meal"), free: tr("free time"), pray: tr("prayer"), raid: tr("raid"),
    campfire: tr("campfire"), banditfire: tr("bandit campfire"), barracks: tr("barracks"), camp: tr("camp"), chore: tr("farmyard"), den: tr("den"), field: tr("field"), house: tr("cottage"),
    hunting: tr("hunting ground"), pasture: tr("pasture"), shrine: tr("shrine"), social: tr("meeting place"),
};
const TRAITS = { courage: tr("courage"), curiosity: tr("curiosity"), diligence: tr("diligence"), piety: tr("piety"), sociability: tr("sociability"), aggression: tr("aggression") };
const pick = (table, key) => Object.prototype.hasOwnProperty.call(table, key) ? table[key] : null;

function value(raw) {
    if (raw === undefined || raw === null) return "";
    if (Array.isArray(raw)) return raw.length === 2 && raw.every(x => typeof x === "number") ? `${raw[0]}–${raw[1]}` : raw.map(value).join(", ");
    if (typeof raw === "object") return Object.entries(raw).map(([k, v]) => `${k}: ${value(v)}`).join(", ");
    const text = String(raw);
    if (text.startsWith("$")) return text.slice(1) + tr(" (parameter)");
    return pick(VALUES, text) || pick(OPTIONS, text) || text;
}
const cut = (text, max) => text.length > max ? text.slice(0, max - 1) + "…" : text;
const first = raw => Array.isArray(raw) ? tr`'${raw[0]}'` + (raw.length > 1 ? ` (+${raw.length - 1})` : "") : tr`'${raw}'`;
const steps = args => (args.walk === true ? tr("walks") : args.walk === false ? tr("runs") : "");
const join = (...parts) => parts.filter(Boolean).join(", ");

// One line under the name of a node: what exactly it does, without opening its fields.
const SUMMARY = {
    Use: a => a.tree ? String(a.tree) : tr("choose a tree"),
    Selector: a => a.abort === "LowerPriority" ? tr("the more important interrupts the less important") : "",
    Sequence: a => a.abort === "Self" ? tr("conditions watched all the time") : "",
    Chance: a => a.p === undefined ? "" : typeof a.p === "number" ? `${Math.round(a.p * 100)}%` : value(a.p),
    Cooldown: a => a.seconds === undefined ? "" : `${value(a.seconds)} s`,
    TimeLimit: a => a.seconds === undefined ? "" : `${value(a.seconds)} s`,
    Wait: a => a.seconds === undefined ? "" : `${value(a.seconds)} s`,
    Repeat: a => a.count === undefined || a.count < 0 ? tr("endlessly") : tr`${a.count} times`,
    Retry: a => tr`${a.attempts === undefined ? 3 : value(a.attempts)} tries`,
    Guard: a => a.if && typeof a.if === "object" ? summary(a.if.type, a.if.args || a.if) : value(a.if),
    Option: a => (Array.isArray(a.considerations) ? a.considerations : a.considerations ? [a.considerations] : [])
        .map(c => String((typeof c === "string" ? c : c.source) || "")).map(s => s.replace(/^\w+:/, "")).map(s => pick(TRAITS, s) || value(s)).join(" + "),
    Compare: a => join([value(a.key), a.op === undefined ? tr("is there") : pick(OPTIONS, a.op) || a.op, a.value === undefined ? "" : value(a.value)].filter(Boolean).join(" ")),
    SetValue: a => `${value(a.key)} = ${a.value === undefined ? tr("(remove)") : value(a.value)}`,
    Log: a => value(a.text),
    MoveTo: a => join(value(a.target), steps(a)),
    Chase: a => value(a.target === undefined ? "enemy" : a.target),
    Flee: a => value(a.from === undefined ? "threat" : a.from),
    Face: a => value(a.target),
    InRange: a => join(value(a.target === undefined ? "enemy" : a.target), a.distance === undefined ? "" : tr`up to ${value(a.distance)} cm`),
    Patrol: a => value(a.kind === undefined ? tr("patrol") : a.kind),
    Wander: a => join(a.around === undefined ? "" : tr("around: ") + value(a.around), tr`up to ${a.radius === undefined ? 600 : value(a.radius)} cm`),
    Animate: a => join(value(a.loop || a.enter), a.seconds === undefined ? "" : value(a.seconds) + " s"),
    Gesture: a => value(a.anim),
    Satisfy: a => value(a.need),
    Say: a => a.lines === undefined ? "" : first(a.lines),
    UseMob: a => join(value(a.scheme), a.seconds === undefined ? "" : value(a.seconds) + " s"),
    UseItem: a => join(value(a.item), a.seconds === undefined ? "" : value(a.seconds) + " s"),
    UsePlace: a => value(a.kind || a.role || a.id),
    Attack: a => value(a.target === undefined ? "enemy" : a.target),
    DrawWeapon: a => a.mode ? value(a.mode) : "",
    RaiseAlarm: a => value(a.about === undefined ? "threat" : a.about),
};
function summary(type, args) {
    try { return cut(SUMMARY[type] ? String(SUMMARY[type](args || {}) || "") : "", 60); } catch { return ""; }
}

// ---------- whole sentences for the overview (BT-FLOW.JS) ----------
const seconds = raw => raw === undefined ? "?" : `${value(raw)} s`;
const quoted = raw => {
    const list = Array.isArray(raw) ? raw : [raw];
    const first = `„${value(list[0]).replace(/\{(player|target)\}/g, tr("(name)"))}”`;
    if (list.length < 2) return first;
    return list.length === 2 ? tr`${first} (or another line)` : tr`${first} (or ${list.length - 1} others)`;
};
// "bb:spot.center" → "middle: place", "at:farm-stove" → "farm-stove".
function place(raw) {
    const text = String(raw ?? "");
    const inner = text.replace(/^(bb|at):/, "");
    return inner.endsWith(".center") ? tr("middle: ") + value(inner.slice(0, -7)) : value(inner);
}
const GESTURES = {
    T_PLUNDER: tr("bends down and picks"), T_SEARCH: tr("looks around"), T_GETLOST: tr("waves away"), T_GETLOST2: tr("waves away"), T_WARN: tr("threatens"), T_YES: tr("nods"), T_NO: tr("shakes the head"),
    T_FORGETIT: tr("waves a hand"), T_GREETNOV: tr("bows"), T_COMEOVERHERE: tr("beckons"), T_DONTKNOW: tr("shrugs"), T_BORINGKICK: tr("kicks out of boredom"),
};
const POSES = { S_SIT: tr("sits on the ground"), S_SLEEPGROUND: tr("sleeps on the ground"), S_WASH: tr("washes and scrubs"), S_PRAY: tr("prays"), S_LGUARD: tr("stands guard"), S_HGUARD: tr("stands guard") };
const gesture = raw => { const list = [...new Set((Array.isArray(raw) ? raw : [raw]).map(x => pick(GESTURES, x) || (/^T_DIALOGGESTURE/.test(x) ? tr("gestures") : value(x))))]; return list.slice(0, 3).join(" / ") + (list.length > 3 ? " / …" : ""); };
const go = (a, where) => a.walk === true ? tr`Walks to: ${where}` : tr`Runs to: ${where}`;
const SENTENCE = {
    MoveTo: a => go(a, place(a.target)),
    Wander: a => tr`Strolls: ${place(a.around ?? "here")}, up to ${value(a.radius ?? 600)} cm`,
    Chase: a => tr`Chases: ${place(a.target ?? "enemy")}`,
    Flee: a => tr`Flees from: ${place(a.from ?? "threat")}`,
    Patrol: a => tr`Goes to the next point: ${value(a.kind ?? tr("patrol"))}`,
    Face: a => tr`Turns towards: ${place(a.target)}`,
    Animate: a => join(tr`Animation: ${pick(POSES, a.loop) || value(a.loop || a.enter)}`, seconds(a.seconds ?? 10)),
    Gesture: a => tr`Gesture: ${gesture(a.anim)}`,
    Say: a => tr`Says: ${quoted(a.lines)}`,
    UseMob: a => join(tr`Uses: ${value(a.scheme)}`, a.seconds === undefined ? "" : seconds(a.seconds)),
    UseItem: a => join(tr`Uses: ${value(a.item)}`, seconds(a.seconds ?? 20)),
    DrawWeapon: a => tr("Draws a weapon") + (a.mode ? ": " + value(a.mode) : ""),
    Sheathe: () => tr("Sheathes the weapon"),
    Attack: a => tr`Strikes: ${place(a.target ?? "enemy")}`,
    RaiseAlarm: a => tr`Raises the alarm, cause: ${place(a.about ?? "threat")}`,
    SetValue: a => a.value === undefined || a.value === null ? tr`Forgets: ${value(a.key)}` : tr`Remembers: ${value(a.key)} = ${value(a.value)}`,
    Wait: a => tr`Waits ${seconds(a.seconds)}`,
    Log: a => tr`Writes to the log: ${value(a.text)}`,
    Succeed: () => tr("Does nothing (success)"), Fail: () => tr("Breaks off (failure)"),
};
const SIGN = { "==": "=", "!=": "≠", "<": "<", "<=": "≤", ">": ">", ">=": "≥" };
// A condition as text, and data to check it live (key, op, value).
function condition(type, args = {}, negate = false) {
    const a = args || {};
    if (type === "Hosted") return { text: negate ? tr("there is nobody nearby") : tr("there is a player nearby"), test: { key: "hosted", op: "==", value: true } };
    if (type === "InRange") {
        const target = a.target ?? "enemy", far = a.distance ?? "$reach";
        return { text: `${place(target)} ${negate ? tr("further than") : tr("no further than")} ${typeof far === "number" ? far + " cm" : tr("reach of a strike")}`,
            test: typeof far === "number" ? { key: String(target).replace(/^bb:/, "") + ".distance", op: "<=", value: far } : null };
    }
    const key = String(a.key ?? "?"), op = a.op ?? "exists", test = { key, op, value: a.value };
    const distance = key.endsWith(".distance");
    const name = distance ? tr("distance: ") + value(key.slice(0, -9)) : value(key);
    let text = op === "exists" ? tr`${name}: is there` : op === "missing" ? tr`${name}: none` : `${name} ${SIGN[op] || op} ${value(a.value)}${distance ? " cm" : ""}`;
    if (negate) text = tr("no: ") + text;
    return { text, test };
}
function sentence(type, args) {
    try { return SENTENCE[type] ? SENTENCE[type](args || {}) : join(pick(NODES, type) || type, summary(type, args)); } catch { return pick(NODES, type) || type; }
}

window.BTE_LABELS = {
    seconds, sentence, condition,
    node: type => pick(NODES, type) || type,
    field: name => pick(FIELDS, name) || name,
    option: name => pick(OPTIONS, name) || name,
    trait: name => pick(TRAITS, name) || name,
    value, summary,
    // "day › works › Sequence › Animate": only names given by the author, and at the end what it does now.
    path(text) {
        const parts = String(text || "").split(" › ").filter(Boolean);
        return parts.filter((part, index) => index === parts.length - 1 || !pick(NODES, part)).map(part => pick(NODES, part) || part).join(" › ");
    },
};
})();
