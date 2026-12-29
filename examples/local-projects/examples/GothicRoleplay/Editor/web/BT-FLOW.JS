// The overview: a behaviour tree as WHEN → DOES cards with subtrees unfolded. Only the model of the cards is made here
// (without the DOM); BT-EDITOR.JS draws it. Every row has the id of its path: "n3" is a node of the open tree, "n3>n1" the
// node n1 of the subtree inserted in n3 (the server counts them the same way: EditorService.Live).
(() => {
"use strict";
const S = window.BTE_LABELS;
const CONDITIONS = new Set(["Compare", "InRange", "Hosted"]);
const BRANCHES = {
    Selector: a => a.abort === "LowerPriority" ? tr("Does the first thing that fits. The more important interrupts the less important") : tr("Does the first thing that fits"),
    RandomSelector: () => tr("Tries in random order"),
    WeightedRandom: () => tr("Draws one"),
    UtilitySelector: () => tr("Does what has the highest score now"),
};
const MAX_DEPTH = 40;

function build(root, trees, scope) {
    const cards = [];

    const bind = (value, vars) => {
        if (typeof value === "string" && value.startsWith("$")) {
            const name = Object.keys(vars).find(key => key.toLowerCase() === value.slice(1).toLowerCase());
            return name === undefined ? value : vars[name];
        }
        if (Array.isArray(value)) return value.map(item => bind(item, vars));
        return value;
    };
    const bindArgs = (args, vars) => Object.fromEntries(Object.entries(args || {}).map(([key, value]) => [key, bind(value, vars)]));

    // Unfolds "Use" to the root of the subtree. ids: all nodes whose state is about this place.
    function open(node, vars, prefix, depth) {
        const at = { node, vars, prefix, id: prefix + node.id, ids: [prefix + node.id], name: node.name || "", tree: null, missing: null, depth };
        while (at.node.type === "Use") {
            const args = bindArgs(at.node.args, at.vars), target = trees[args.tree];
            if (!target || at.depth >= MAX_DEPTH) { at.missing = String(args.tree || "?"); return at; }
            const given = at.node.args.with && typeof at.node.args.with === "object" ? bindArgs(at.node.args.with, at.vars) : {};
            at.vars = { ...at.vars, ...given };
            at.prefix = at.id + ">";
            at.tree = at.tree || String(args.tree);
            at.node = target;
            at.id = at.prefix + target.id;
            at.ids.push(at.id);
            at.name = at.name || target.name || "";
            at.depth++;
        }
        at.args = bindArgs(at.node.args, at.vars);
        if (at.node.type === "InRange" && at.args.distance === undefined) at.args.distance = bind("$reach", at.vars);
        return at;
    }
    const kids = at => (at.node.children || []).map(child => open(child, at.vars, at.prefix, at.depth + 1));

    // Decorators that say "when" or "how many times" become a note instead of a separate block.
    const TAGS = {
        Succeeder: () => "", Failer: () => tr("always a failure"), Once: () => tr("only once"),
        Cooldown: a => tr`at most once per ${S.seconds(a.seconds)}`,
        Chance: a => typeof a.p === "number" ? tr`chance ${Math.round(a.p * 100)}%` : tr`chance ${S.value(a.p)}`,
        Repeat: a => a.untilFailure === true ? tr("repeats until a failure") : a.count === undefined || a.count < 0 ? tr("repeats endlessly") : tr`repeats ${a.count} times`,
        Retry: a => tr`tries again up to ${a.attempts === undefined ? 3 : a.attempts} times`,
        TimeLimit: a => tr`at most ${S.seconds(a.seconds)}`,
        UsePlace: a => tr`takes a place: ${S.value(a.kind || a.id)}`,
        Satisfy: a => tr`satisfies: ${S.value(a.need)}`,
        Guard: a => tr("as long as ") + (a.if && typeof a.if === "object" ? S.condition(a.if.type, a.if.args || a.if).text : tr("condition")),
    };
    function peel(at) {
        const out = { at, name: at.name, tree: at.tree, tags: [], ids: [...at.ids], negate: false, score: null };
        for (;;) {
            const type = out.at.node.type, args = out.at.args;
            if (out.at.missing) return out;
            if (type !== "Inverter" && type !== "Option" && !TAGS[type]) return out;
            const child = kids(out.at)[0];
            if (!child) return out;
            if (type === "Inverter") out.negate = !out.negate;
            else if (type === "Option") out.score = { id: out.at.id, text: S.summary("Option", args) || tr("always the same"), weight: args.weight };
            else { const text = TAGS[type](args); if (text) out.tags.push({ id: out.at.id, type, text }); }
            out.at = child;
            out.ids.push(...child.ids);
            out.name = out.name || child.name;
            out.tree = out.tree || child.tree;
        }
    }
    const isCondition = item => !item.at.missing && CONDITIONS.has(item.at.node.type) && !item.tags.length;
    const isBranch = item => !item.at.missing && !!BRANCHES[item.at.node.type];
    const isLeaf = item => !!item.at.missing || !(item.at.node.children || []).length;
    const conditionRow = item => ({ kind: "when", id: item.at.id, ids: item.ids, name: item.name, negate: item.negate, ...S.condition(item.at.node.type, item.at.args, item.negate) });

    function leafRow(item, indent, prefix) {
        const text = item.at.missing ? tr`Missing tree: ${item.at.missing}` : S.sentence(item.at.node.type, item.at.args);
        return { kind: "do", id: item.at.id, ids: item.ids, indent, prefix, name: item.name, tags: item.tags.map(tag => tag.text), text: item.negate ? tr("Not: ") + text : text };
    }
    // Steps of one card; a branch stays a row the next cards come out of.
    function emit(item, rows, indent) {
        if (isCondition(item)) { rows.push({ ...conditionRow(item), kind: "check", indent }); return; }
        if (isLeaf(item)) { rows.push(leafRow(item, indent)); return; }
        const tags = item.tags.map(tag => tag.text), type = item.at.node.type;
        if (isBranch(item)) {
            const options = kids(item.at).map(peel);
            const row = { kind: "branch", id: item.at.id, ids: item.ids, indent, tags, name: item.name, text: BRANCHES[type](item.at.args), cards: [] };
            // Only single activities: a list is enough, without separate cards.
            if (type === "Selector" && options.every(option => isLeaf(option) && !isCondition(option))) {
                rows.push({ ...row, kind: "group", text: tr("The first that succeeds") });
                options.forEach((option, index) => rows.push(leafRow(option, indent + 1, index ? tr("or") : "")));
                return;
            }
            rows.push(row);
            row.cards = options.map((option, index) => card(option, index + 1, options.length, type));
            return;
        }
        const label = type === "Parallel" ? tr("At the same time") : type === "RandomSequence" ? tr("In random order") : "";
        const grouped = tags.length || label || item.name;
        if (grouped) rows.push({ kind: "group", id: item.at.id, ids: item.ids, indent, tags, name: item.name, text: label });
        for (const child of kids(item.at)) emit(peel(child), rows, indent + (grouped ? 1 : 0));
    }
    function card(item, order, count, parentType) {
        const result = { id: item.ids[0], ids: item.ids, core: item.at.id, order: count > 1 ? order : 0, title: item.name || "", tree: item.tree, when: [], rows: [], otherwise: "" };
        cards.push(result);
        if (item.score) result.when.push({ kind: "when", id: item.score.id, ids: [], name: "", text: tr`score: ${item.score.text}${item.score.weight === undefined ? "" : tr`, weight ${S.value(item.score.weight)}`}` });
        let rest = [item];
        // Conditions from the beginning of a sequence and "when" of decorators go to the top of the card.
        while (rest.length === 1 && !isLeaf(rest[0]) && !isBranch(rest[0])) {
            const head = rest[0], type = head.at.node.type;
            for (const tag of head.tags) result.when.push({ kind: "when", id: tag.id, ids: [], name: "", text: tag.text.replace(/^zajmuje miejsce/, tr("free place")) });
            head.tags = [];
            if (type !== "Sequence") break;
            if (head !== item && head.name && !result.title) result.title = head.name;
            rest = kids(head.at).map(peel);
            while (rest.length && isCondition(rest[0])) result.when.push(conditionRow(rest.shift()));
        }
        if (rest.length === 1 && rest[0] === item && isLeaf(item)) {
            result.rows.push({ ...leafRow(item, 0), name: "" });
        } else {
            for (const child of rest) {
                if (child === item) child.name = "";
                emit(child, result.rows, 0);
            }
        }
        // A subtree often checks the same as the card (e.g. "enemy: is there"): once is enough.
        result.rows = result.rows.filter(row => row.kind !== "check" || !result.when.some(one => one.text === row.text));
        if (!result.title) {
            const only = result.rows.length === 1 && result.rows[0].kind === "do" && !result.rows[0].tags.length ? result.rows[0] : null;
            if (only) { result.title = only.text; result.core = only.id; result.ids = [...new Set([...result.ids, ...only.ids])]; result.rows = []; }
            else result.title = item.tree || result.when.find(one => one.text.startsWith(tr("free place: ")))?.text.slice(tr("free place: ").length) || (result.rows[0]?.kind === "do" ? result.rows[0].text : S.node(item.at.node.type));
        }
        if (count > 1 && !result.when.length && parentType === "Selector") result.otherwise = order === count ? tr("Otherwise") : tr("Tries");
        return result;
    }

    const first = root ? card(peel(open(root, scope || {}, "", 0)), 0, 1, "") : null;
    return { root: first, cards };
}

window.BTE_FLOW = { build };
})();
