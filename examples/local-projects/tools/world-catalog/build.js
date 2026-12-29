// Makes the catalogue of the world builder (F4, docs/budowanie.md) from the files of the game:
//   node tools/world-catalog/build.js "C:/Program Files (x86)/Steam/steamapps/common/Gothic II"
// Things: every mesh, with pictures made once and not in this repository (PICTURES). Mobs: objects the authors of the game placed
// for using, drawn here. Effects: particles that play without an end.
const fs = require("fs");
const path = require("path");
const { openVdf, encodePng } = require("../../tests/native-ui/gothic.js");
const { previewModels } = require("../../tests/native-ui/models.js");
const { readParticles } = require("./particles.js");

const ROOT = path.resolve(__dirname, "../..");
const WEB = path.join(ROOT, "examples/GothicRoleplay/Editor/web");
const PICTURES = path.join(ROOT, "examples/BotArena/Ui");
const TILE = 128;
const COLUMNS = 8;
const GROUPS = {
    nw: "Khorinis", ow: "Valley of Mines", oc: "Old Camp", nc: "New Camp", addon: "Jharkendar", dt: "Demon tower",
    min: "Mines", tpl: "Temples", orc: "Orcs", evt: "Mechanisms", items: "Items", other: "Other",
};
const EFFECT_GROUPS = [
    ["Fire and light", /FIRE|TORCH|COAL|LIGHTCONE|WOOD_LIGHT|SPARKS|FLAME/],
    ["Smoke and fog", /SMOKE|FOG|VAPOUR|DUST|CLOUD/],
    ["Water", /WATER|BUBBLE|FOUNTAIN|SPLASH|OUTLET|DROPS|SOAP|SNOW/],
    ["Nature", /FLIES|FLY|GLOWWORM|LEAVES|SWARM/],
    ["Magic", /./],
];
// Effects of weapons, single spells in flight and the menu make no sense standing in the world.
const NOT_EFFECTS = /^(OLD_|TEST|MFX_TEST|MFX_BOD|CAST\d|FB|MENU|FIRE_MENU|PFX|PRACTICE|FIRE_MODEL|SMOKE_MODEL|DRAGON_EYE|UNDEAD_DRAGON)|DUMMY|ARROW|BOLT_CAST|INVISIBLE/;
const MOB_GROUPS = [
    ["Seats", /^(BENCH|CHAIR|THRONE)/],
    ["Beds", /^BED/],
    ["Kitchen", /^(STOVE|CAULDRON|PAN|BARBQ|FIREPLACE_GROUND)/],
    ["Smithy", /^BS/],
    ["Alchemy and books", /^(LAB|RMAKER|BOOK|HERB)/],
    ["Shrines", /^INNOS/],
    ["Work", /^(BAUMSAEGE|REPAIR|ORE)/],
    ["Lamps", /^FIREPLACE/],
    ["Chests", /^(CHEST|TREASURE)/],
    ["Doors and ladders", /^(DOOR|LADDER)/],
    ["Switches", /^(LEVER|TOUCHPLATE|TURNSWITCH|VWHEEL)/],
    ["Other", /./],
];
const WITH_MOBS = ["oCMobInter", "oCMobBed", "oCMobDoor", "oCMobContainer", "oCMobSwitch", "oCMobWheel", "oCMobFire", "oCMobLadder"];
// Need a mechanism of the original world around them.
const NOT_MOBS = /^(TOUCHPLATE_SEQ|INVISIBLE)|_LOCKED|LOCKED\./;

function worldsOf(gothic) {
    return ["Worlds.vdf", "Worlds_Addon.vdf"].flatMap(name => {
        const volume = openVdf(path.join(gothic, "Data", name));
        return Object.keys(volume.files).filter(file => file.endsWith(".ZEN")).map(file => volume.read(file).toString("latin1"));
    });
}

function mobsOf(worlds) {
    const found = new Map();
    for (const text of worlds) {
        for (const match of text.matchAll(/ (oCMob\w+):[\w:]* /g)) {
            const model = /([A-Z0-9_]+\.(?:MDS|ASC))/i.exec(text.slice(match.index, match.index + 900))?.[1].toUpperCase();
            if (model && WITH_MOBS.includes(match[1]) && !NOT_MOBS.test(model)) {
                const name = /MOBNAME_[A-Z_0-9]+/i.exec(text.slice(match.index, match.index + 900))?.[0].toUpperCase() ?? "";
                found.set(model, found.get(model) || name);
            }
        }
    }

    // The same furniture saved under two kinds of a model file.
    return [...found].filter(([model]) => !(model.endsWith(".ASC") && found.has(model.replace(".ASC", ".MDS")))).sort();
}

function drawMobs(models, gothic) {
    const artist = previewModels(gothic);
    const rows = Math.ceil(models.length / COLUMNS);
    const sheet = Buffer.alloc(COLUMNS * TILE * rows * TILE * 4);
    const drawn = [];
    for (const [model, name] of models) {
        const picture = artist.mob(model, TILE);
        if (!picture) {
            console.log("no mesh, left out: " + model);
            continue;
        }

        const [column, row] = [drawn.length % COLUMNS, Math.floor(drawn.length / COLUMNS)];
        for (let y = 0; y < TILE; y++) {
            picture.copy(sheet, ((row * TILE + y) * COLUMNS + column) * TILE * 4, y * TILE * 4, (y + 1) * TILE * 4);
        }

        drawn.push([model, name, drawn.length]);
    }

    fs.writeFileSync(path.join(WEB, "BT-MOBS.PNG"), encodePng(COLUMNS * TILE, rows * TILE, sheet));
    return {
        columns: COLUMNS,
        rows,
        // model, name of the game, number of the picture
        groups: MOB_GROUPS.map(([title, pattern], index) => ({
            title,
            items: drawn.filter(([model]) => MOB_GROUPS.findIndex(([, other]) => other.test(model)) === index),
        })).filter(group => group.items.length > 0),
    };
}

function effectsOf(gothic, worlds) {
    const used = new Set(worlds.flatMap(text => [...text.matchAll(/([A-Z0-9_]+)\.PFX/gi)].map(match => match[1].toUpperCase())));
    const effects = readParticles(path.join(gothic, "_work/data/Scripts/_compiled/PARTICLEFX.DAT"))
        .filter(effect => effect.isEndless && !NOT_EFFECTS.test(effect.name));
    return EFFECT_GROUPS.map(([title, pattern], index) => ({
        title,
        items: effects
            .filter(effect => EFFECT_GROUPS.findIndex(([, other]) => other.test(effect.name)) === index)
            .sort((a, b) => used.has(b.name) - used.has(a.name) || a.name.localeCompare(b.name))
            .map(effect => ({ name: effect.name + ".PFX", isUsed: used.has(effect.name), color: effect.color })),
    }));
}

function thingsOf() {
    const pictures = JSON.parse(fs.readFileSync(path.join(PICTURES, "src/data/thumbs.json"), "utf8"));
    const groups = JSON.parse(fs.readFileSync(path.join(PICTURES, "src/data/catalog.json"), "utf8"));
    for (let sheet = 0; sheet < pictures.sheets; sheet++) {
        const number = String(sheet).padStart(2, "0");
        fs.copyFileSync(path.join(PICTURES, `public/BUILDER_T${number}.JPG`), path.join(WEB, `BT-THINGS${number}.JPG`));
    }

    return {
        columns: pictures.cols,
        groups: groups.filter(group => GROUPS[group.id]).map(group => ({
            title: GROUPS[group.id],
            // name, sheet, column, row, width, depth, height (cm)
            items: group.names.filter(name => pictures.items[name] && !name.startsWith("INVISIBLE")).map(name => [name.replace(/\.3DS$/, ""), ...pictures.items[name]]),
        })),
    };
}

const gothic = process.argv[2];
const worlds = worldsOf(gothic);
const catalog = { things: thingsOf(), mobs: drawMobs(mobsOf(worlds), gothic), effects: effectsOf(gothic, worlds) };
fs.writeFileSync(path.join(WEB, "BT-CATALOG.JS"), "// Made by tools/world-catalog/build.js from the files of the game.\nwindow.BTE_CATALOG = " + JSON.stringify(catalog) + ";\n");
console.log(`things ${catalog.things.groups.reduce((sum, group) => sum + group.items.length, 0)}, mobs ${catalog.mobs.groups.map(group => group.title + " " + group.items.length).join(", ")}, effects ${catalog.effects.map(group => group.title + " " + group.items.length).join(", ")}`);
