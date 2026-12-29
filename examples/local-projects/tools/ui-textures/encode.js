// Gothic's own formats: ZTEX textures and the VDF volume.
const DXT1 = 10;
const DXT3 = 12;

function textureHeader(format, size) {
    const header = Buffer.alloc(36);
    header.write("ZTEX", 0, "latin1");
    [0, format, size, size, 1, size, size, 0xffffffff].forEach((value, i) => {
        header.writeUInt32LE(value, 4 + i * 4);
    });

    return header;
}

function pack565([red, green, blue]) {
    const part = (value, steps) => Math.round((Math.max(0, Math.min(255, value)) * steps) / 255);
    return (part(red, 31) << 11) | (part(green, 63) << 5) | part(blue, 31);
}

function unpack565(color) {
    return [((color >> 11) * 255) / 31, (((color >> 5) & 63) * 255) / 63, ((color & 31) * 255) / 31];
}

function encodeColorBlock(pixels) {
    const block = Buffer.alloc(8);
    const brightness = ([red, green, blue]) => red + green + blue;
    const sorted = [...pixels].sort((a, b) => brightness(a) - brightness(b));
    let first = pack565(sorted[15].map(value => value + 2));
    let second = pack565(sorted[0].map(value => value - 2));

    if (first < second) {
        [first, second] = [second, first];
    }

    block.writeUInt16LE(first, 0);
    block.writeUInt16LE(second, 2);
    if (first === second) {
        return block;
    }

    const a = unpack565(first);
    const b = unpack565(second);
    const palette = [a, b, a.map((v, i) => (2 * v + b[i]) / 3), a.map((v, i) => (v + 2 * b[i]) / 3)];
    let bits = 0;

    pixels.forEach((color, i) => {
        const errors = palette.map(entry => entry.reduce((sum, v, c) => sum + (v - color[c]) ** 2, 0));
        bits |= errors.indexOf(Math.min(...errors)) << (2 * i);
    });

    block.writeUInt32LE(bits >>> 0, 4);
    return block;
}

function packVdf(files) {
    const DATA_FILE = 0x20;
    const LAST_ENTRY = 0x40000000;
    const HEADER = 296;
    const ENTRY = 80;

    const header = Buffer.alloc(HEADER, 0x1a);
    const table = Buffer.alloc(files.length * ENTRY);
    let offset = HEADER + table.length;

    files.forEach((file, i) => {
        const at = i * ENTRY;
        table.write(file.name.padEnd(64), at, "latin1");
        table.writeUInt32LE(offset, at + 64);
        table.writeUInt32LE(file.data.length, at + 68);
        table.writeUInt32LE(i === files.length - 1 ? LAST_ENTRY : 0, at + 72);
        table.writeUInt32LE(DATA_FILE, at + 76);
        offset += file.data.length;
    });

    const DOS_DATE_2026_01_01 = 0x5c210000;
    header.write("PSVDSC_V2.00\n\r\n\r", 256, "latin1");
    [files.length, files.length, DOS_DATE_2026_01_01, offset, HEADER, ENTRY].forEach((value, i) => {
        header.writeUInt32LE(value, 272 + i * 4);
    });

    return Buffer.concat([header, table, ...files.map(file => file.data)]);
}

module.exports = { DXT1, DXT3, textureHeader, encodeColorBlock, packVdf };
