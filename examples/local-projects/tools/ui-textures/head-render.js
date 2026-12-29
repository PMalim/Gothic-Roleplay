// A small software renderer: a head seen slightly from the side, lit from the upper left, on the dark ground of our windows.
const SAMPLES = 3;
const TURN = 0.42;
const TILT = 0.06;
const LIGHT = [-0.5, 0.5, 0.71];
const AMBIENT = 0.5;
const DIFFUSE = 0.72;
const MARGIN = 0.05;

// In the bone of the head X points up. The engine is left-handed, so Y goes to the right of the picture.
function rotate([up, right, front]) {
    const [x, y, z] = [right, up, front];
    const turnedX = x * Math.cos(TURN) + z * Math.sin(TURN);
    const turnedZ = -x * Math.sin(TURN) + z * Math.cos(TURN);
    return [turnedX, y * Math.cos(TILT) + turnedZ * Math.sin(TILT), turnedZ * Math.cos(TILT) - y * Math.sin(TILT)];
}

function sample(texture, u, v) {
    const wrap = (value, size) => ((value % size) + size) % size;
    const x = u * texture.w - 0.5;
    const y = v * texture.h - 0.5;
    const left = Math.floor(x);
    const top = Math.floor(y);
    const color = [0, 0, 0];

    for (const [dx, dy] of [[0, 0], [1, 0], [0, 1], [1, 1]]) {
        const weight = (dx ? x - left : 1 - x + left) * (dy ? y - top : 1 - y + top);
        const at = (wrap(top + dy, texture.h) * texture.w + wrap(left + dx, texture.w)) * 4;
        for (let i = 0; i < 3; i++) {
            color[i] += texture.px[at + i] * weight;
        }
    }

    return color;
}

function ground(x, y) {
    const glow = Math.max(0, 1 - Math.hypot(x - 0.5, y - 0.42) / 0.75);
    return [20 + 26 * glow, 19 + 23 * glow, 17 + 19 * glow];
}

// Bounds come from the face alone, so every head fills its frame in the same way.
function frameOf(head) {
    const points = head.positions.map(rotate);
    const xs = points.map(point => point[0]);
    const ys = points.map(point => point[1]);
    const [minX, maxX, minY, maxY] = [Math.min(...xs), Math.max(...xs), Math.min(...ys), Math.max(...ys)];
    const size = Math.max(maxX - minX, maxY - minY) * (1 + 2 * MARGIN);
    return { x: (minX + maxX - size) / 2, y: (minY + maxY + size) / 2, size };
}

function project(head) {
    const frame = frameOf(head);
    return head.parts.map(part => ({
        texture: part.texture,
        triangles: part.triangles.map(triangle => triangle.map(corner => {
            const [x, y, z] = rotate(corner.position);
            const normal = rotate(corner.normal);
            const lit = Math.max(0, normal[0] * LIGHT[0] + normal[1] * LIGHT[1] + normal[2] * LIGHT[2]);
            return { x: (x - frame.x) / frame.size, y: (frame.y - y) / frame.size, z, uv: corner.uv, light: AMBIENT + DIFFUSE * lit };
        })),
    }));
}

function renderHead(parts, textureOf, size) {
    const side = size * SAMPLES;
    const depth = new Float32Array(side * side).fill(-Infinity);
    const color = new Float32Array(side * side * 3);

    for (let i = 0; i < side * side; i++) {
        color.set(ground(((i % side) + 0.5) / side, (Math.floor(i / side) + 0.5) / side), i * 3);
    }

    for (const part of parts) {
        const texture = textureOf(part.texture);
        for (const [a, b, c] of part.triangles) {
            const area = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
            if (area === 0) {
                continue;
            }

            const from = axis => Math.max(0, Math.floor(Math.min(a[axis], b[axis], c[axis]) * side));
            const to = axis => Math.min(side - 1, Math.ceil(Math.max(a[axis], b[axis], c[axis]) * side));
            for (let py = from("y"); py <= to("y"); py++) {
                for (let px = from("x"); px <= to("x"); px++) {
                    const x = (px + 0.5) / side;
                    const y = (py + 0.5) / side;
                    const wb = ((x - a.x) * (c.y - a.y) - (c.x - a.x) * (y - a.y)) / area;
                    const wc = ((b.x - a.x) * (y - a.y) - (x - a.x) * (b.y - a.y)) / area;
                    const wa = 1 - wb - wc;
                    const at = py * side + px;
                    const z = wa * a.z + wb * b.z + wc * c.z;
                    if (wa < 0 || wb < 0 || wc < 0 || z <= depth[at]) {
                        continue;
                    }

                    const mix = pick => wa * pick(a) + wb * pick(b) + wc * pick(c);
                    const light = mix(corner => corner.light);
                    const texel = sample(texture, mix(corner => corner.uv[0]), mix(corner => corner.uv[1]));
                    depth[at] = z;
                    color.set(texel.map(value => Math.min(255, value * light)), at * 3);
                }
            }
        }
    }

    return (px, py) => {
        const sum = [0, 0, 0];
        for (let sy = 0; sy < SAMPLES; sy++) {
            for (let sx = 0; sx < SAMPLES; sx++) {
                const at = ((py * SAMPLES + sy) * side + px * SAMPLES + sx) * 3;
                sum.forEach((_, i) => { sum[i] += color[at + i]; });
            }
        }

        return sum.map(value => value / (SAMPLES * SAMPLES));
    };
}

module.exports = { project, renderHead };
