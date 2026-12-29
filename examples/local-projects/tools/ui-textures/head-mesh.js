// Reads a head of the game: the MMB file holds a mesh (chunk B100) with parts for the face, the mouth and the teeth.
const MESH = 0xb100;
const PART_FIELDS = 20;

function findChunk(file, wanted) {
    let at = 0;

    while (at < file.length) {
        const size = file.readUInt32LE(at + 2);
        if (file.readUInt16LE(at) === wanted) {
            return file.subarray(at + 6, at + 6 + size);
        }

        at += 6 + size;
    }

    throw Error("No mesh in the head");
}

function readVector(data, at) {
    return [data.readFloatLE(at), data.readFloatLE(at + 4), data.readFloatLE(at + 8)];
}

function readHead(file) {
    const chunk = findChunk(file, MESH);
    const dataSize = chunk.readUInt32LE(2);
    const data = chunk.subarray(6, 6 + dataSize);
    const head = 6 + dataSize;
    const partCount = chunk[head];
    const field = index => chunk.readUInt32LE(head + 1 + index * 4);

    const positions = Array.from({ length: field(1) }, (_, i) => readVector(data, field(0) + i * 12));
    const textures = [...chunk.subarray(head).toString("latin1").matchAll(/HUM_(HEAD|MOUTH|TEETH)_V0(_C0)?\.TGA/g)].map(match => match[0]);

    const parts = Array.from({ length: partCount }, (_, part) => {
        const start = 4 + part * PART_FIELDS;
        const corners = Array.from({ length: field(start + 3) }, (_, i) => {
            const at = field(start + 2) + i * 24;
            return {
                normal: readVector(data, at),
                uv: [data.readFloatLE(at + 12), data.readFloatLE(at + 16)],
                position: positions[data.readUInt16LE(at + 20)],
            };
        });

        const triangles = Array.from({ length: field(start + 1) }, (_, i) =>
            [0, 2, 4].map(offset => corners[data.readUInt16LE(field(start) + i * 6 + offset)])
        );

        return { texture: textures[part], triangles };
    });

    return { positions, parts };
}

module.exports = { readHead };
