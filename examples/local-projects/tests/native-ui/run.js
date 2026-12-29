const fs = require("fs");
const path = require("path");
const { run } = require("./vm.js");
const { gothicFonts } = require("./gothic.js");

const TESTS = path.join(__dirname, "tests");
const HELPERS = path.join(__dirname, "helpers.nut");

async function runSuite(name, server, fonts) {
    const { out, ok } = await run({
        server,
        fonts,
        scripts: [HELPERS, ...(name === "prologue.nut" ? [path.join(__dirname, "scene.nut")] : []), path.join(TESTS, name)],
    });

    const summary = out.match(/NUI DONE (\d+ ok, (\d+) failed)/);

    if (!ok || !summary) {
        console.log(`${name}: BRAK WYNIKU`);
        console.log(out.slice(-3000));
        return false;
    }

    console.log(`${name}: ${summary[1]}`);

    if (summary[2] !== "0") {
        const failures = out.split(/\r?\n/).filter(line => /NUI FAIL|NUI  /.test(line));
        console.log(failures.join("\n"));
        return false;
    }

    return true;
}

async function main() {
    const [server, gothic, only] = process.argv.slice(2);

    if (!server) {
        console.error("Uzycie: node run.js <folder serwera G2O> [folder Gothica] [zestaw,zestaw]");
        process.exit(2);
    }

    const fonts = gothic ? gothicFonts(gothic) : {};
    const suites = fs.readdirSync(TESTS).filter(name => name.endsWith(".nut") && (!only || only.split(",").includes(name.slice(0, -4))));
    const results = await Promise.all(suites.map(name => runSuite(name, server, fonts)));

    process.exit(results.every(Boolean) ? 0 : 1);
}

main();
