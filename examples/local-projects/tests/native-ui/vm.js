const fs = require("fs");
const os = require("os");
const path = require("path");
const { spawn } = require("child_process");

const CLIENT_ROOT = path.resolve(__dirname, "../../server/gothic-roleplay/client");
// Scripts that need the running game or are replaced by stubs.nut.
const SKIPPED = [
    "generated/",
    "npc/editor/",
    "npc/navigation/",
    "npc/overlay/loop.nut",
    "npc/overlay/messages.nut",
    "npc/movement/loop.nut",
    "npc/movement/actions/flee.nut",
    "npc/movement/actions/follow.nut",
];
const FONT_NAMES = ["FONT_DEFAULT", "FONT_OLD_10_WHITE_HI", "FONT_OLD_20_WHITE_HI"];

function listedScripts(file) {
    if (!file.endsWith(".xml")) {
        return [file];
    }

    const xml = fs.readFileSync(file, "utf8").replace(/<!--[\s\S]*?-->/g, "");
    const matches = [...xml.matchAll(/<(?:script|import) src="([^"]+)"/g)];
    return matches.flatMap(match => listedScripts(path.join(path.dirname(file), match[1])));
}

function clientScripts() {
    return listedScripts(path.join(CLIENT_ROOT, "client.xml")).filter(file => {
        const name = path.relative(CLIENT_ROOT, file).replaceAll("\\", "/");
        return !SKIPPED.some(start => name.startsWith(start));
    });
}

function fontScript(fonts) {
    const lines = FONT_NAMES.map(name => {
        const fallback = Array(256).fill(name.includes("20") ? 15 : 9);
        const widths = fonts[name] ? fonts[name].w : fallback;
        return `FakeFonts["${name}.TGA"] <- [${widths.join(",")}];`;
    });

    return ["FakeFonts <- {};", ...lines].join("\n");
}

let started = 0;

// Suites run side by side, so every server of one run gets its own three ports.
function serverConfig(scripts) {
    const port = 29400 + ((process.pid % 25) * 40 + started++ % 40) * 3;
    const tags = scripts.map(name => `    <script src="${name}" type="server" />`).join("\n");

    return `<server>
    <debug chcp="1250" log_level="trace" client_port="${port + 1}" server_port="${port + 2}">false</debug>
    <config public=false host_name="ui-test" max_slots=1 port=${port} />
    <master url="http://127.0.0.1:9" />
    <version build=0 />
    <world name="NEWWORLD\\NEWWORLD.ZEN" />
    <description src="description.html" />
${tags}
    <mds src="mds.xml" />
    <faceani src="faceani.xml" />
</server>`;
}

function prepareServer(server, scripts, fonts) {
    const folder = fs.mkdtempSync(path.join(os.tmpdir(), "native-ui-"));
    fs.cpSync(server, folder, {
        recursive: true,
        filter: file => !/[\\/](logs|cache|database)$/.test(file),
    });

    const names = [];
    const addScript = (name, content) => {
        const file = String(names.length).padStart(3, "0") + "-" + name;
        fs.writeFileSync(path.join(folder, file), content);
        names.push(file);
    };

    addScript("fonts.nut", fontScript(fonts));
    for (const file of [path.join(__dirname, "stubs.nut"), ...clientScripts(), ...scripts]) {
        addScript(path.basename(file), fs.readFileSync(file));
    }

    fs.writeFileSync(path.join(folder, "config.xml"), serverConfig(names));
    return folder;
}

async function removeFolder(folder) {
    const attempts = 20;

    for (let i = 0; i < attempts; i++) {
        try {
            fs.rmSync(folder, { recursive: true, force: true });
            return;
        } catch {
            await new Promise(resolve => setTimeout(resolve, 300));
        }
    }

    console.warn("Zostal folder " + folder);
}

function runServer(folder, seconds) {
    return new Promise(resolve => {
        const child = spawn(path.join(folder, "G2O_Server.x64.exe"), { cwd: folder });
        let out = "";
        let ok = false;

        const timer = setTimeout(() => child.kill(), seconds * 1000);

        const read = data => {
            out += data.toString("latin1");

            if (!ok && /NUI DONE [^\r\n]*[\r\n]/.test(out)) {
                ok = true;
                child.kill();
            } else if (/Syntax error|Server failed to start/.test(out)) {
                child.kill();
            }
        };

        child.stdout.on("data", read);
        child.stderr.on("data", read);
        child.on("exit", () => {
            clearTimeout(timer);
            resolve({ out, ok });
        });
    });
}

async function run({ server, scripts = [], fonts = {}, seconds = 40 }) {
    const folder = prepareServer(server, scripts, fonts);
    const result = await runServer(folder, seconds);
    await removeFolder(folder);
    return result;
}

module.exports = { run };
