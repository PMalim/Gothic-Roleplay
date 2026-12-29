// Portraits of the player list: every head of the character creator with every face, drawn from the game's own files.
// node tools/ui-textures/heads.js <gothic>
const fs = require("fs");
const path = require("path");
const { openVdf, gothicFiles, decodeTexture } = require("../../tests/native-ui/gothic.js");
const { DXT1, textureHeader, encodeColorBlock, packVdf } = require("./encode.js");
const { readHead } = require("./head-mesh.js");
const { project, renderHead } = require("./head-render.js");

const OUTPUT = path.resolve(__dirname, "../../server/gothic-roleplay/resources/NPCB_HEADS.VDF");
const SIZE = 64;
const GROUPS = [
    { heads: ["BALD", "FATBALD", "FIGHTER", "PONY", "THIEF", "PSIONIC"], first: 0, last: 136 },
    { heads: ["BABE", "BABE1", "BABE4", "BABE6", "BABE8", "BABEHAIR"], first: 137, last: 158 },
];

const gothic = process.argv[2];
const animations = openVdf(path.join(gothic, "Data", "Anims.vdf"));
const readTexture = gothicFiles(gothic);
const textures = new Map();

function texture(name) {
    if (!textures.has(name)) {
        const file = readTexture(name.replace(".TGA", "-C.TEX"));
        textures.set(name, file ? decodeTexture(file) : null);
    }

    return textures.get(name);
}

function encode(pixel) {
    const blocks = [];
    for (let by = 0; by < SIZE; by += 4) {
        for (let bx = 0; bx < SIZE; bx += 4) {
            blocks.push(encodeColorBlock(Array.from({ length: 16 }, (_, i) => pixel(bx + (i % 4), by + (i >> 2)))));
        }
    }

    return Buffer.concat([textureHeader(DXT1, SIZE), ...blocks]);
}

const files = [];
for (const group of GROUPS) {
    for (const head of group.heads) {
        const parts = project(readHead(animations.read("HUM_HEAD_" + head + ".MMB")));
        for (let face = group.first; face <= group.last; face++) {
            const skin = texture("HUM_HEAD_V" + face + "_C0.TGA");
            if (skin === null) {
                console.log("No texture of face " + face);
                continue;
            }

            const pixel = renderHead(parts, name => (name.startsWith("HUM_HEAD") ? skin : texture(name)), SIZE);
            files.push({ name: "NPCB_HEAD_" + head + "_" + face + "-C.TEX", data: encode(pixel) });
        }
    }
}

fs.writeFileSync(OUTPUT, packVdf(files));
console.log(files.length + " portraits: " + OUTPUT);
