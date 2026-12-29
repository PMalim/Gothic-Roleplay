// Draws items and a dressed character from the game's own meshes, only for the preview page.
const fs = require("fs");
const path = require("path");
const { openVdf, gothicFiles, decodeTexture, encodePng } = require("./gothic.js");

const SAMPLES = 2;
const LIGHT = [-0.45, 0.5, 0.74];

function vector(data, at) {
    return [data.readFloatLE(at), data.readFloatLE(at + 4), data.readFloatLE(at + 8)];
}

function chunksOf(file) {
    const chunks = [];
    for (let at = 0; at + 6 <= file.length;) {
        const size = file.readUInt32LE(at + 2);
        chunks.push({ id: file.readUInt16LE(at), data: file.subarray(at + 6, at + 6 + size) });
        at += 6 + size;
    }

    return chunks;
}

function readMesh(chunk) {
    const dataSize = chunk.readUInt32LE(2);
    const data = chunk.subarray(6, 6 + dataSize);
    const head = 6 + dataSize;
    const field = index => chunk.readUInt32LE(head + 1 + index * 4);
    const positions = Array.from({ length: field(1) }, (_, i) => vector(data, field(0) + i * 12));
    const names = [...chunk.subarray(head).toString("latin1").matchAll(/pB([A-Z0-9_\-]+\.TGA)/gi)].map(match => match[1].toUpperCase());

    const parts = Array.from({ length: chunk[head] }, (_, part) => {
        const start = 4 + part * 20;
        const corners = Array.from({ length: field(start + 3) }, (_, i) => {
            const at = field(start + 2) + i * 24;
            return { uv: [data.readFloatLE(at + 12), data.readFloatLE(at + 16)], index: data.readUInt16LE(at + 20) };
        });

        const triangles = Array.from({ length: field(start + 1) }, (_, i) =>
            [0, 2, 4].map(offset => corners[data.readUInt16LE(field(start) + i * 6 + offset)])
        );

        return { texture: names[part], triangles };
    });

    return { positions, parts };
}

function readSkin(file, matrices) {
    const chunks = chunksOf(file);
    const at = chunks.findIndex(chunk => chunk.id === 0xb100);
    const mesh = readMesh(chunks[at].data);
    const weights = chunks[at + 1].data;
    let offset = 4;

    mesh.positions = mesh.positions.map(() => {
        const count = weights.readUInt32LE(offset);
        const sum = [0, 0, 0];
        offset += 4;

        for (let i = 0; i < count; i++) {
            const weight = weights.readFloatLE(offset);
            const moved = transform(matrices[weights[offset + 16]].matrix, vector(weights, offset + 4));
            sum.forEach((_, axis) => { sum[axis] += moved[axis] * weight; });
            offset += 17;
        }

        return sum;
    });

    return mesh;
}

function transform(m, [x, y, z]) {
    return [0, 1, 2].map(row => m[row * 4] * x + m[row * 4 + 1] * y + m[row * 4 + 2] * z + m[row * 4 + 3]);
}

function multiply(a, b) {
    return Array.from({ length: 16 }, (_, i) => [0, 1, 2, 3].reduce((sum, k) => sum + a[(i >> 2) * 4 + k] * b[k * 4 + (i % 4)], 0));
}

// Turns a bone and everything below it around its own beginning, in the space of the model.
function turned(matrix, angle) {
    const [c, s] = [Math.cos(angle), Math.sin(angle)];
    const [x, y] = [matrix[3], matrix[7]];
    const turn = [c, -s, 0, x - c * x + s * y, s, c, 0, y - s * x - c * y, 0, 0, 1, 0, 0, 0, 0, 1];
    return multiply(turn, matrix);
}

function readSkeleton(file, pose) {
    const data = chunksOf(file).find(chunk => chunk.id === 0xd100).data;
    const nodes = [];
    let at = 6;

    for (let i = 0; i < data.readUInt16LE(4); i++) {
        const end = data.indexOf(10, at);
        const name = data.toString("latin1", at, end);
        const parent = data.readInt16LE(end + 1);
        const local = Array.from({ length: 16 }, (_, k) => data.readFloatLE(end + 3 + k * 4));
        let matrix = parent >= 0 ? multiply(nodes[parent].matrix, local) : local;
        if (pose[name]) {
            matrix = turned(matrix, pose[name]);
        }

        nodes.push({ name, matrix });
        at = end + 67;
    }

    return nodes;
}

function normalize(v) {
    const length = Math.hypot(...v) || 1;
    return v.map(value => value / length);
}

function normalsOf(mesh, points) {
    const normals = points.map(() => [0, 0, 0]);
    for (const part of mesh.parts) {
        for (const triangle of part.triangles) {
            const [a, b, c] = triangle.map(corner => points[corner.index]);
            const [u, v] = [b.map((value, i) => value - a[i]), c.map((value, i) => value - a[i])];
            const normal = [u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]];
            triangle.forEach(corner => normal.forEach((value, i) => { normals[corner.index][i] += value; }));
        }
    }

    return normals.map(normalize);
}

function render(meshes, textureOf, view, width, height) {
    const pixels = draw(meshes, textureOf, view, width, height);
    return "data:image/png;base64," + encodePng(width, height, pixels).toString("base64");
}

function draw(meshes, textureOf, view, width, height) {
    const [w, h] = [width * SAMPLES, height * SAMPLES];
    const placed = meshes.map(mesh => ({ mesh, points: mesh.positions.map(view) }));
    const all = placed.flatMap(entry => entry.points);
    const range = axis => all.reduce(([low, high], point) => [Math.min(low, point[axis]), Math.max(high, point[axis])], [Infinity, -Infinity]);
    const [[left, right], [bottom, top]] = [range(0), range(1)];
    const scale = Math.min(w * 0.94 / (right - left), h * 0.94 / (top - bottom));
    const toScreen = ([x, y, z]) => [(x - (left + right) / 2) * scale + w / 2, h / 2 - (y - (top + bottom) / 2) * scale, z];
    const depth = new Float32Array(w * h).fill(-Infinity);
    const color = new Float32Array(w * h * 4);

    for (const { mesh, points } of placed) {
        const normals = normalsOf(mesh, points);
        const screen = points.map(toScreen);
        for (const part of mesh.parts) {
            const texture = textureOf(part.texture);
            for (const triangle of part.triangles) {
                const [a, b, c] = triangle.map(corner => screen[corner.index]);
                const area = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1]);
                if (area === 0) {
                    continue;
                }

                const light = triangle.map(({ index }) => 0.62 + 0.62 * Math.abs(normals[index].reduce((sum, value, i) => sum + value * LIGHT[i], 0)));
                for (let y = Math.max(0, Math.floor(Math.min(a[1], b[1], c[1]))); y <= Math.min(h - 1, Math.max(a[1], b[1], c[1])); y++) {
                    for (let x = Math.max(0, Math.floor(Math.min(a[0], b[0], c[0]))); x <= Math.min(w - 1, Math.max(a[0], b[0], c[0])); x++) {
                        const wb = ((x + 0.5 - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (y + 0.5 - a[1])) / area;
                        const wc = ((b[0] - a[0]) * (y + 0.5 - a[1]) - (x + 0.5 - a[0]) * (b[1] - a[1])) / area;
                        const wa = 1 - wb - wc;
                        const z = wa * a[2] + wb * b[2] + wc * c[2];
                        const at = y * w + x;
                        if (wa < 0 || wb < 0 || wc < 0 || z <= depth[at]) {
                            continue;
                        }

                        const mix = pick => wa * pick(0) + wb * pick(1) + wc * pick(2);
                        const wrap = (value, size) => ((Math.floor(value * size) % size) + size) % size;
                        const from = (wrap(mix(i => triangle[i].uv[1]), texture.h) * texture.w + wrap(mix(i => triangle[i].uv[0]), texture.w)) * 4;
                        if (texture.px[from + 3] < 128) {
                            continue;
                        }

                        const lit = mix(i => light[i]);
                        depth[at] = z;
                        color.set([texture.px[from] * lit, texture.px[from + 1] * lit, texture.px[from + 2] * lit, 255], at * 4);
                    }
                }
            }
        }
    }

    const pixels = Buffer.alloc(width * height * 4);
    for (let i = 0; i < width * height; i++) {
        const sum = [0, 0, 0, 0];
        for (let s = 0; s < SAMPLES * SAMPLES; s++) {
            const at = ((Math.floor(i / width) * SAMPLES + (s >> 1)) * w + (i % width) * SAMPLES + (s & 1)) * 4;
            sum.forEach((_, k) => { sum[k] += color[at + k]; });
        }

        const covered = sum[3] / 255 || 1;
        for (let k = 0; k < 3; k++) {
            pixels[i * 4 + k] = Math.min(255, sum[k] / covered);
        }

        pixels[i * 4 + 3] = sum[3] / (SAMPLES * SAMPLES);
    }

    return pixels;
}

function turnView(turn, tilt, roll = 0) {
    const [ct, st, cl, sl, cr, sr] = [Math.cos(turn), Math.sin(turn), Math.cos(tilt), Math.sin(tilt), Math.cos(roll), Math.sin(roll)];
    return ([mirrored, y, z]) => {
        const x = -mirrored;
        const [x1, z1] = [x * ct + z * st, z * ct - x * st];
        const [y1, z2] = [y * cl + z1 * sl, z1 * cl - y * sl];
        return [x1 * cr - y1 * sr, x1 * sr + y1 * cr, z2];
    };
}

const ITEM_MESHES = {
    ITMW_1H_VLK_DAGGER: "ITMW_005_1H_DAGGER_01.MRM",
    ITRW_BOW_L_01: "ITRW_BOW_L_01.MMB",
    ITWR_MAP_NEWWORLD: "ITWR_MAP_01.MRM",
};

// The thinnest side of an item looks at the viewer.
function itemView(positions) {
    const size = [0, 1, 2].map(axis => Math.max(...positions.map(p => p[axis])) - Math.min(...positions.map(p => p[axis])));
    const long = size.indexOf(Math.max(...size));
    const thin = size.indexOf(Math.min(...size));
    const other = 3 - long - thin;
    const isLong = size[long] > 2.2 * size[other];
    const view = turnView(0.35, 0.3, isLong ? -0.75 : 0);
    if (long === thin) {
        return view;
    }

    if (positions.isGarment) {
        const flat = turnView(0, 0);
        return position => flat([-position[long], position[other], position[thin]]);
    }

    return size[thin] * 3 < size[long]
        ? position => view([position[other], position[long], position[thin]])
        : turnView(0.5, 0.35);
}

function previewModels(gothic) {
    const volumes = ["Meshes.vdf", "Meshes_Addon.vdf", "Anims.vdf", "Anims_Addon.vdf"].map(name => openVdf(path.join(gothic, "Data", name)));
    const readTexture = gothicFiles(gothic);
    const textures = new Map();
    const read = name => volumes.find(volume => name in volume.files)?.read(name);

    const textureOf = name => {
        if (!textures.has(name)) {
            const file = name && readTexture(name.replace(/\.TGA$/, "-C.TEX"));
            textures.set(name, file ? decodeTexture(file) : { w: 1, h: 1, px: [130, 110, 90, 255] });
        }

        return textures.get(name);
    };

    const item = instance => {
        const file = read(ITEM_MESHES[instance] ?? instance + ".MRM");
        if (!file) {
            return null;
        }

        const mesh = readMesh(chunksOf(file).find(chunk => chunk.id === 0xb100).data);
        mesh.positions.isGarment = instance.startsWith("ITAR_");
        return render([mesh], textureOf, itemView(mesh.positions), 160, 160);
    };

    const hero = (armour, headModel, face) => {
        const pose = { "BIP01 L UPPERARM": 0.95, "BIP01 R UPPERARM": -0.95 };
        const skeleton = readSkeleton(read("HUMANS.MDH"), pose);
        const body = readSkin(read(armour + ".MDM"), skeleton);
        const head = readMesh(chunksOf(read(headModel + ".MMB")).find(chunk => chunk.id === 0xb100).data);
        const neck = skeleton.find(node => node.name === "BIP01 HEAD").matrix;
        head.positions = head.positions.map(position => transform(neck, position));
        head.parts.forEach(part => { part.texture = part.texture.replace("HUM_HEAD_V0", "HUM_HEAD_V" + face); });
        return render([body, head], textureOf, turnView(0.35, 0.05), 300, 760);
    };

    // Furniture and devices: every part hangs on its own bone. Returns raw pixels.
    const mob = (model, size) => {
        const name = model.replace(/\.\w+$/, "");
        const whole = read(name + ".MDL");
        const body = read(name + ".MDM") ?? whole;
        const bones = read(name + ".MDH") ?? whole;
        if (!body || !bones) {
            const solid = read(name + ".MRM");
            return solid ? draw([readMesh(chunksOf(solid).find(chunk => chunk.id === 0xb100).data)], textureOf, turnView(0.6, -0.4), size, size) : null;
        }

        const skeleton = readSkeleton(bones, {});
        const chunks = chunksOf(body);
        const list = chunks.find(chunk => chunk.id === 0xd020);
        if (!list) {
            return draw([readSkin(body, skeleton)], textureOf, turnView(0.6, -0.4), size, size);
        }

        const names = list.data.toString("latin1", 2).split("\n");
        const parts = chunks.filter(chunk => chunk.id === 0xb100).map((chunk, index) => {
            const mesh = readMesh(chunk.data);
            const bone = skeleton.find(node => node.name === names[index]);
            if (bone) {
                mesh.positions = mesh.positions.map(position => transform(bone.matrix, position));
            }

            return mesh;
        });
        return draw(parts, textureOf, turnView(0.6, -0.4), size, size);
    };

    return { item, hero, mob };
}

module.exports = { previewModels };

if (require.main === module) {
    const models = previewModels(process.argv[2]);
    const save = (name, picture) => picture && fs.writeFileSync(path.join(process.argv[3], name + ".png"), Buffer.from(picture.split(",")[1], "base64"));
    save("hero", models.hero("ARMOR_VLK_L", "HUM_HEAD_PONY", 18));
    for (const name of ["ITMW_1H_VLK_DAGGER", "ITFO_APPLE", "ITAR_VLK_L", "ITRW_BOW_L_01", "ITWR_MAP_NEWWORLD", "ITMI_LUTE", "ITMI_GOLD", "ITRI_HP_01", "ITSC_LIGHT", "ITPO_HEALTH_01", "ITRW_ARROW"]) {
        save(name, models.item(name));
    }
}
