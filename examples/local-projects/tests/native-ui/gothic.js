const fs = require("fs");
const path = require("path");
const zlib = require("zlib");

const VDF_ENTRY_SIZE = 80;
const VDF_DIRECTORY_FLAG = 0x80000000;

const TEXTURE_FORMAT = { DXT1: 10, DXT2: 11, DXT3: 12, DXT5: 14 };
const BYTES_PER_PIXEL = { 0: 4, 1: 4, 2: 4, 3: 4, 4: 3, 5: 3, 6: 2, 7: 2, 8: 2 };

const FONT_NAMES = ["FONT_DEFAULT", "FONT_OLD_10_WHITE_HI", "FONT_OLD_20_WHITE_HI"];

function openVdf(file) {
    const handle = fs.openSync(file, "r");

    const readAt = (offset, size) => {
        const buffer = Buffer.alloc(size);
        fs.readSync(handle, buffer, 0, size, offset);
        return buffer;
    };

    const header = readAt(256, 40);
    const count = header.readUInt32LE(16);
    const table = readAt(header.readUInt32LE(32), count * VDF_ENTRY_SIZE);
    const files = {};

    for (let i = 0; i < count; i++) {
        const entry = i * VDF_ENTRY_SIZE;
        const type = table.readUInt32LE(entry + 72);

        if (type & VDF_DIRECTORY_FLAG) {
            continue;
        }

        const name = table.toString("latin1", entry, entry + 64).trim().toUpperCase();
        files[name] = {
            offset: table.readUInt32LE(entry + 64),
            size: table.readUInt32LE(entry + 68),
        };
    }

    return {
        files,
        read: name => readAt(files[name].offset, files[name].size),
    };
}

function rgb565(color) {
    return [
        Math.trunc((((color >> 11) & 31) * 255) / 31),
        Math.trunc((((color >> 5) & 63) * 255) / 63),
        Math.trunc(((color & 31) * 255) / 31),
    ];
}

function dxtPalette(first, second, format) {
    const a = rgb565(first);
    const b = rgb565(second);

    if (first > second || format !== TEXTURE_FORMAT.DXT1) {
        return [
            a,
            b,
            a.map((value, i) => Math.trunc((2 * value + b[i]) / 3)),
            a.map((value, i) => Math.trunc((value + 2 * b[i]) / 3)),
        ];
    }

    const transparent = [0, 0, 0, 0];
    return [a, b, a.map((value, i) => (value + b[i]) >> 1), transparent];
}

function decodeDxt(data, format, width, height) {
    const pixels = Buffer.alloc(width * height * 4);
    const blockSize = format === TEXTURE_FORMAT.DXT1 ? 8 : 16;
    const blockCount = Math.max(1, width >> 2) * Math.max(1, height >> 2);
    const hasAlphaBlock = format === TEXTURE_FORMAT.DXT2 || format === TEXTURE_FORMAT.DXT3;
    let block = data.length - blockCount * blockSize;

    for (let blockY = 0; blockY < height; blockY += 4) {
        for (let blockX = 0; blockX < width; blockX += 4) {
            const colors = block + blockSize - 8;
            const bits = data.readUInt32LE(colors + 4);
            const palette = dxtPalette(
                data.readUInt16LE(colors),
                data.readUInt16LE(colors + 2),
                format
            );

            for (let i = 0; i < 16; i++) {
                const x = blockX + (i % 4);
                const y = blockY + (i >> 2);

                if (x >= width || y >= height) {
                    continue;
                }

                const color = palette[(bits >>> (2 * i)) & 3];
                let alpha = color[3] === 0 ? 0 : 255;

                if (hasAlphaBlock) {
                    alpha = ((data[block + (i >> 1)] >> ((i & 1) * 4)) & 15) * 17;
                }

                pixels.set([color[0], color[1], color[2], alpha], (y * width + x) * 4);
            }

            block += blockSize;
        }
    }

    return pixels;
}

function decodePixel(data, offset, format) {
    const [a, b, c, d] = data.subarray(offset, offset + 4);

    switch (format) {
        case 0:
            return [c, b, a, d];
        case 1:
            return [a, b, c, d];
        case 2:
            return [b, c, d, a];
        case 3:
            return [d, c, b, a];
        case 4:
            return [c, b, a, 255];
        case 5:
            return [a, b, c, 255];
    }

    const value = data.readUInt16LE(offset);

    if (format === 6) {
        return [
            ((value >> 8) & 15) * 17,
            ((value >> 4) & 15) * 17,
            (value & 15) * 17,
            (value >> 12) * 17,
        ];
    }

    if (format === 7) {
        return [
            ((value >> 10) & 31) * 8,
            ((value >> 5) & 31) * 8,
            (value & 31) * 8,
            value >> 15 ? 255 : 0,
        ];
    }

    return [...rgb565(value), 255];
}

function decodeRaw(data, format, width, height) {
    const size = BYTES_PER_PIXEL[format];

    if (!size) {
        throw Error("Nieznany format tekstury: " + format);
    }

    const pixels = Buffer.alloc(width * height * 4);
    const start = data.length - width * height * size;

    for (let i = 0; i < width * height; i++) {
        pixels.set(decodePixel(data, start + i * size, format), i * 4);
    }

    return pixels;
}

function decodeTexture(data) {
    const format = data.readUInt32LE(8);
    const w = data.readUInt32LE(12);
    const h = data.readUInt32LE(16);
    const compressed = format >= TEXTURE_FORMAT.DXT1 && format <= TEXTURE_FORMAT.DXT5;
    const px = compressed ? decodeDxt(data, format, w, h) : decodeRaw(data, format, w, h);

    return { w, h, px };
}

function decodeFont(data) {
    const NEWLINE = 10;
    const nameStart = data.indexOf(NEWLINE) + 1;
    let offset = data.indexOf(NEWLINE, nameStart) + 1;

    const height = data.readUInt32LE(offset);
    const count = data.readUInt32LE(offset + 4);
    offset += 8;

    const w = [...data.subarray(offset, offset + count)];
    offset += count;

    const uv = [];
    for (let i = 0; i < count; i++) {
        const topLeft = offset + i * 8;
        const bottomRight = topLeft + count * 8;

        uv.push([
            data.readFloatLE(topLeft),
            data.readFloatLE(topLeft + 4),
            data.readFloatLE(bottomRight),
            data.readFloatLE(bottomRight + 4),
        ]);
    }

    return { height, w, uv };
}

const CRC_TABLE = Array.from({ length: 256 }, (_, index) => {
    let value = index;

    for (let bit = 0; bit < 8; bit++) {
        value = value & 1 ? 0xedb88320 ^ (value >>> 1) : value >>> 1;
    }

    return value >>> 0;
});

function crc32(data) {
    let value = ~0;

    for (const byte of data) {
        value = CRC_TABLE[(value ^ byte) & 255] ^ (value >>> 8);
    }

    return ~value >>> 0;
}

function pngChunk(type, data) {
    const length = Buffer.alloc(4);
    length.writeUInt32BE(data.length);

    const body = Buffer.concat([Buffer.from(type), data]);
    const checksum = Buffer.alloc(4);
    checksum.writeUInt32BE(crc32(body));

    return Buffer.concat([length, body, checksum]);
}

function encodePng(width, height, pixels) {
    const signature = Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]);
    const stride = width * 4;

    const header = Buffer.alloc(13);
    header.writeUInt32BE(width, 0);
    header.writeUInt32BE(height, 4);
    header[8] = 8;
    header[9] = 6;

    const rows = Buffer.alloc((stride + 1) * height);
    for (let y = 0; y < height; y++) {
        pixels.copy(rows, y * (stride + 1) + 1, y * stride, (y + 1) * stride);
    }

    return Buffer.concat([
        signature,
        pngChunk("IHDR", header),
        pngChunk("IDAT", zlib.deflateSync(rows)),
        pngChunk("IEND", Buffer.alloc(0)),
    ]);
}

const RESOURCES = path.resolve(__dirname, "../../server/gothic-roleplay/resources");
const UI_VOLUMES = ["NPCB_UI.VDF", "NPCB_HEADS.VDF"].map(name => path.join(RESOURCES, name));

function gothicFiles(gothic) {
    const gothicVolumes = ["Textures_Addon.vdf", "Textures.vdf"]
        .map(name => path.join(gothic, "Data", name))
        .filter(file => fs.existsSync(file));

    if (gothicVolumes.length === 0) {
        throw Error("Nie ma Data/Textures.vdf w " + gothic);
    }

    const volumes = [...UI_VOLUMES.filter(file => fs.existsSync(file)), ...gothicVolumes].map(openVdf);

    return name => {
        const volume = volumes.find(candidate => name in candidate.files);
        return volume ? volume.read(name) : null;
    };
}

function gothicFonts(gothic) {
    const read = gothicFiles(gothic);
    return Object.fromEntries(FONT_NAMES.map(name => [name, decodeFont(read(name + ".FNT"))]));
}

module.exports = { openVdf, gothicFiles, gothicFonts, decodeTexture, encodePng };
