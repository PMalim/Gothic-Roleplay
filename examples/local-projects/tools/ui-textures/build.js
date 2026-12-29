const fs = require("fs");
const path = require("path");
const icons = { ...require("./icons.js"), ...require("./bonuses.js"), ...require("./daytime.js"), ...require("./chat.js"), ...require("./gods.js") };
const panel = require("./panel.js");
const { DXT1, DXT3, textureHeader, encodeColorBlock, packVdf } = require("./encode.js");

const OUTPUT = path.resolve(__dirname, "../../server/gothic-roleplay/resources/NPCB_UI.VDF");
const SIZE = 64;
const SAMPLES = 4;

function insidePolygon(points, x, y) {
    let inside = false;

    for (let i = 0, j = points.length - 1; i < points.length; j = i++) {
        const [x1, y1] = points[i];
        const [x2, y2] = points[j];

        if (y1 > y !== y2 > y && x < ((x2 - x1) * (y - y1)) / (y2 - y1) + x1) {
            inside = !inside;
        }
    }

    return inside;
}

function nearSegment([x1, y1], [x2, y2], x, y) {
    const dx = x2 - x1;
    const dy = y2 - y1;
    const t = Math.min(1, Math.max(0, ((x - x1) * dx + (y - y1) * dy) / (dx * dx + dy * dy)));
    return Math.hypot(x - x1 - t * dx, y - y1 - t * dy);
}

function covers(shape, x, y) {
    if (shape.kind === "circle") {
        return Math.hypot(x - shape.x, y - shape.y) <= shape.r;
    }

    if (shape.kind === "line") {
        return shape.points
            .slice(1)
            .some((point, i) => nearSegment(shape.points[i], point, x, y) <= shape.width / 2);
    }

    return insidePolygon(shape.points, x, y);
}

function drawn(shapes, x, y) {
    return shapes.reduce((on, shape) => (covers(shape, x, y) ? !shape.cut : on), false);
}

function coverage(shapes, px, py, zoom) {
    let hits = 0;

    for (let sy = 0; sy < SAMPLES; sy++) {
        for (let sx = 0; sx < SAMPLES; sx++) {
            hits += drawn(shapes, (px + (sx + 0.5) / SAMPLES) * zoom, (py + (sy + 0.5) / SAMPLES) * zoom);
        }
    }

    return hits / (SAMPLES * SAMPLES);
}

function encodePanel() {
    const blocks = [];
    for (let by = 0; by < panel.SIZE; by += 4) {
        for (let bx = 0; bx < panel.SIZE; bx += 4) {
            const pixels = Array.from({ length: 16 }, (_, i) => panel.pixel(bx + (i % 4), by + (i >> 2)));
            blocks.push(encodeColorBlock(pixels));
        }
    }

    return Buffer.concat([textureHeader(DXT1, panel.SIZE), ...blocks]);
}

function opacity(icon, px, py, zoom) {
    const x = (px + 0.5) * zoom;
    const y = (py + 0.5) * zoom;

    if (icon.alpha) {
        return icon.alpha(x, y);
    }

    return coverage(icon.shapes ?? icon, px, py, zoom) * (icon.mask ? icon.mask(x, y) : 1);
}

function encodeTexture(icon) {
    const size = Array.isArray(icon) ? SIZE : icon.size;
    const header = textureHeader(DXT3, size);
    const blocks = [];

    for (let by = 0; by < size; by += 4) {
        for (let bx = 0; bx < size; bx += 4) {
            const block = Buffer.alloc(16);

            for (let i = 0; i < 16; i++) {
                const alpha = Math.round(opacity(icon, bx + (i % 4), by + (i >> 2), SIZE / size) * 15);
                block[i >> 1] |= alpha << ((i & 1) * 4);
            }

            block.writeUInt32LE(0xffffffff, 8);
            blocks.push(block);
        }
    }

    return Buffer.concat([header, ...blocks]);
}

const files = Object.entries(icons)
    .map(([name, icon]) => ({ name: name + "-C.TEX", data: encodeTexture(icon) }))
    .concat({ name: "NPCB_PANEL-C.TEX", data: encodePanel() })
    .sort((a, b) => (a.name < b.name ? -1 : 1));

fs.mkdirSync(path.dirname(OUTPUT), { recursive: true });
fs.writeFileSync(OUTPUT, packVdf(files));
console.log(`${files.length} tekstur: ${OUTPUT}`);
