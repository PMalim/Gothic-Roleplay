// Arranging the diagram: rows from the cause (top) to the effect (bottom), and in a row as near as possible to what a thing
// is joined with.
export const NODE = { width: 184, height: 72, gapX: 14, gapY: 38 };
/** How much room in a row an arrow gets that only passes it. */
const LANE = 10;

/** Arrows without those that turn back. */
function forwardOnly(keys, edges) {
    const next = new Map(keys.map(key => [key, edges.filter(edge => edge.from === key)]));
    const state = new Map();
    const kept = [];
    const visit = key => {
        state.set(key, "open");
        for (const edge of next.get(key)) {
            if (state.get(edge.to) === "open") continue;
            kept.push(edge);
            if (!state.has(edge.to)) visit(edge.to);
        }
        state.set(key, "closed");
    };
    keys.forEach(key => { if (!state.has(key)) visit(key); });
    return kept;
}

function rowsOf(keys, edges) {
    const row = new Map(keys.map(key => [key, 0]));
    // Without cycles the longest way settles after at most one pass per node.
    for (let isMoved = true; isMoved;) {
        isMoved = false;
        for (const { from, to } of edges) {
            if (row.get(to) > row.get(from)) continue;
            row.set(to, row.get(from) + 1);
            isMoved = true;
        }
    }
    // What nothing leads to stands right before its first effect.
    for (const key of keys) {
        const effects = edges.filter(edge => edge.from === key).map(edge => row.get(edge.to));
        if (effects.length > 0 && !edges.some(edge => edge.to === key)) row.set(key, Math.min(...effects) - 1);
    }
    // Moved causes may leave a row empty.
    const used = [...new Set(row.values())].sort((a, b) => a - b);
    return new Map([...row].map(([key, index]) => [key, used.indexOf(index)]));
}

const mean = numbers => numbers.reduce((sum, number) => sum + number, 0) / numbers.length;

/** An arrow over several rows gets its own place next to the cards in each of them. */
function withLanes(edges, row) {
    const steps = [];
    const lanes = new Map();
    for (const edge of edges) {
        const way = [edge.from];
        for (let index = row.get(edge.from) + 1; index < row.get(edge.to); index++) {
            const lane = `lane:${edge.from}>${edge.to}:${index}`;
            row.set(lane, index);
            way.push(lane);
        }
        way.push(edge.to);
        lanes.set(edge, way.slice(1, -1));
        way.slice(1).forEach((key, index) => steps.push({ from: way[index], to: key }));
    }
    return { steps, lanes };
}

const widthOf = key => key.startsWith("lane:") ? LANE : NODE.width;

/** Returns { at: Map(key → { x, y }), bends: Map(arrow → [{ x, y }]), width, height }. */
export function layoutOf(keys, allEdges) {
    const inside = new Set(keys);
    const edges = forwardOnly(keys, allEdges.filter(edge => edge.kind !== "hides" && inside.has(edge.from) && inside.has(edge.to)));
    const row = rowsOf(keys, edges);
    const { steps, lanes } = withLanes(edges, row);
    const rows = [];
    for (const [key, index] of row) (rows[index] ??= []).push(key);
    // Middles of the things in every row.
    const middle = new Map();

    function place(list, side, other) {
        const wish = new Map(list.map((key, index) => {
            const near = steps.filter(step => step[side] === key && middle.has(step[other])).map(step => middle.get(step[other]));
            return [key, near.length > 0 ? mean(near) : middle.get(key) ?? index * (NODE.width + NODE.gapX)];
        }));
        list.sort((a, b) => wish.get(a) - wish.get(b));
        let free = -Infinity;
        const spots = list.map(key => {
            const spot = Math.max(free + widthOf(key) / 2, wish.get(key));
            free = spot + widthOf(key) / 2 + NODE.gapX;
            return spot;
        });
        // A crowded row spreads around its middle instead of sliding to one side.
        const shift = mean(spots) - mean([...wish.values()]);
        list.forEach((key, index) => middle.set(key, spots[index] - shift));
    }

    for (let pass = 0; pass < 4; pass++) {
        rows.forEach(list => place(list, "to", "from"));
        [...rows].reverse().forEach(list => place(list, "from", "to"));
    }
    const left = Math.min(...[...middle].map(([key, spot]) => spot - widthOf(key) / 2));
    const spotOf = key => ({ x: Math.round(middle.get(key) - left - widthOf(key) / 2), y: row.get(key) * (NODE.height + NODE.gapY) });
    return {
        at: new Map(keys.map(key => [key, spotOf(key)])),
        bends: new Map([...lanes].map(([edge, way]) => [edge, way.map(key => ({ x: spotOf(key).x + LANE / 2, y: spotOf(key).y }))])),
        width: Math.max(...[...middle].map(([key, spot]) => spot - left + widthOf(key) / 2)),
        height: rows.length * (NODE.height + NODE.gapY) - NODE.gapY,
    };
}
