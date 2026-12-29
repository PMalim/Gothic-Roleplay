// Geometry of outlines: closed lists of points [x, z]. The same rules as in Areas/AreaShape.cs.
export function contains(shape, x, z) {
    let isInside = false;
    for (let i = 0, last = shape.length - 1; i < shape.length; last = i++) {
        const [ax, az] = shape[i];
        const [bx, bz] = shape[last];
        if (az > z !== bz > z && x < (bx - ax) * (z - az) / (bz - az) + ax) isInside = !isInside;
    }
    return isInside;
}

/** In square metres. */
export function sizeOf(shape) {
    let doubled = 0;
    for (let i = 0, last = shape.length - 1; i < shape.length; last = i++) doubled += shape[last][0] * shape[i][1] - shape[i][0] * shape[last][1];
    return Math.abs(doubled) / 2 / 10000;
}

function edgeDistance(shape, x, z) {
    let nearest = Infinity;
    for (let i = 0, last = shape.length - 1; i < shape.length; last = i++) {
        const [ax, az] = shape[last];
        const dx = shape[i][0] - ax;
        const dz = shape[i][1] - az;
        const part = Math.max(0, Math.min(1, ((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz || 1)));
        nearest = Math.min(nearest, Math.hypot(x - ax - part * dx, z - az - part * dz));
    }
    return nearest;
}

export function boxOf(shape) {
    const xs = shape.map(point => point[0]);
    const zs = shape.map(point => point[1]);
    return { left: Math.min(...xs), right: Math.max(...xs), bottom: Math.min(...zs), top: Math.max(...zs) };
}

/** A point surely inside, as far from the edges as a coarse search finds. */
export function middleOf(shape) {
    const { left, right, bottom, top } = boxOf(shape);
    let best = { x: (left + right) / 2, z: (bottom + top) / 2, room: -1 };
    for (let i = 1; i < 16; i++) {
        for (let j = 1; j < 16; j++) {
            const x = left + (right - left) * i / 16;
            const z = bottom + (top - bottom) * j / 16;
            const room = contains(shape, x, z) ? edgeDistance(shape, x, z) : -1;
            if (room > best.room) best = { x, z, room };
        }
    }
    return best;
}

/** Points spread over the outline so that none is close to another. */
export function scatter(shape, count, random = Math.random) {
    const { left, right, bottom, top } = boxOf(shape);
    const points = [];
    const draw = () => {
        for (let i = 0; i < 200; i++) {
            const x = left + (right - left) * random();
            const z = bottom + (top - bottom) * random();
            if (contains(shape, x, z)) return [x, z];
        }
        return null;
    };
    while (points.length < count) {
        let best = null;
        let farthest = -1;
        for (let i = 0; i < 24; i++) {
            const point = draw();
            if (!point) return points;
            // Half of the distance to the edge matters as much as the distance to a neighbour.
            const room = Math.min(edgeDistance(shape, ...point) * 2, ...points.map(other => Math.hypot(other[0] - point[0], other[1] - point[1])));
            if (room > farthest) {
                farthest = room;
                best = point;
            }
        }
        points.push(best);
    }
    return points;
}

/** An outline whose edges cross each other. */
export function crosses(shape) {
    const side = (a, b, c) => Math.sign((b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0]));
    const edges = shape.map((point, index) => [point, shape[(index + 1) % shape.length]]);
    return edges.some(([a, b], i) => edges.some(([c, d], j) =>
        j > i + 1 && !(i === 0 && j === edges.length - 1) && side(a, b, c) * side(a, b, d) < 0 && side(c, d, a) * side(c, d, b) < 0));
}
