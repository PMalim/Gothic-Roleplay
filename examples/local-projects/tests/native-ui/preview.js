const fs = require("fs");
const path = require("path");
const { run } = require("./vm.js");
const { gothicFiles, gothicFonts, decodeTexture, encodePng } = require("./gothic.js");

const OUTPUT = path.resolve(__dirname, "../../build/ui-preview");
const { previewModels } = require("./models.js");

const ITEM_MODEL = "I";
const HERO_MODEL = "H";

function parseViews(out) {
    return [...out.matchAll(/NUI VIEW ([^\r\n\x1b]+)/g)].map(match => match[1].split("|"));
}

function parseErrors(out) {
    return [...out.matchAll(/NUI FAIL ([^\r\n]+)/g)].map(match => match[1]);
}

function groupScenes(views) {
    const scenes = {};

    for (const [scene, ...view] of views) {
        scenes[scene] ??= [];
        scenes[scene].push(view);
    }

    return scenes;
}

function loadTextures(views, gothic, errors) {
    const read = gothicFiles(gothic);
    const textures = {};
    const names = views
        .filter(view => view[1] !== ITEM_MODEL && view[1] !== HERO_MODEL)
        .map(view => view[10].replace(/\.TGA$/i, "").toUpperCase());

    for (const name of new Set(names)) {
        const data = read(name + "-C.TEX");

        if (!data) {
            errors.push("brak tekstury " + name);
            continue;
        }

        const image = decodeTexture(data);
        const png = encodePng(image.w, image.h, image.px);
        textures[name] = "data:image/png;base64," + png.toString("base64");
    }

    return textures;
}

function drawModels(views, gothic) {
    const models = previewModels(gothic);
    const pictures = { HERO: models.hero("ARMOR_VLK_L", "HUM_HEAD_PONY", 18) };

    for (const instance of new Set(views.filter(view => view[1] === ITEM_MODEL).map(view => view[10]))) {
        const picture = models.item(instance);
        if (picture) {
            pictures["ITEM " + instance] = picture;
        }
    }

    return pictures;
}

function writePage(data) {
    const template = fs.readFileSync(path.join(__dirname, "preview.html"), "utf8");
    const json = JSON.stringify(data).replace(/</g, "\\u003c");
    const file = path.join(OUTPUT, "index.html");

    fs.mkdirSync(OUTPUT, { recursive: true });
    fs.writeFileSync(file, template.replace("/*DATA*/", () => `const DATA=${json};`));
    return file;
}

async function main() {
    const [server, gothic, ...customViews] = process.argv.slice(2);

    if (!server || !gothic) {
        console.error("Uzycie: node preview.js <folder serwera G2O> <folder Gothica> [widok.nut ...]");
        process.exit(2);
    }

    const fonts = gothicFonts(gothic);
    const { out, ok } = await run({
        server,
        fonts,
        scripts: [
            path.join(__dirname, "helpers.nut"),
            ...customViews.map(file => path.resolve(file)),
            path.join(__dirname, "preview.nut"),
        ],
    });

    const views = parseViews(out);
    const errors = parseErrors(out);

    if (!ok || views.length === 0) {
        console.error(out.slice(-3000));
        process.exit(1);
    }

    const scenes = groupScenes(views);
    const textures = loadTextures(views, gothic, errors);
    const file = writePage({ scenes, textures: { ...textures, ...drawModels(views, gothic) }, fonts });

    for (const error of errors) {
        console.error("BLAD " + error);
    }

    console.log(`${Object.keys(scenes).length} podgladow: ${file}`);
    process.exit(errors.length ? 1 : 0);
}

main();
