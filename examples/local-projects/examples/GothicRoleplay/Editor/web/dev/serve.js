// Static file server for previewing the tree editor outside the game: node dev/serve.js <web folder> [port] (no dependencies).
const http = require("http");
const fs = require("fs");
const path = require("path");
const root = path.resolve(process.argv[2] || ".");
const port = Number(process.argv[3] || 5181);
const types = { ".html": "text/html; charset=utf-8", ".js": "text/javascript; charset=utf-8", ".css": "text/css; charset=utf-8", ".json": "application/json", ".png": "image/png", ".jpg": "image/jpeg" };
http.createServer((request, response) => {
    let name = decodeURIComponent(new URL(request.url, "http://x").pathname);
    if (name === "/") name = "/BT-EDITOR.HTML";
    if (name === "/TEXTS.JS") {
        // The deployment makes this file; here it comes straight from the translation.
        const { panel } = JSON.parse(fs.readFileSync(path.join(root, "../../../../server/gothic-roleplay/lang/pl.json"), "utf8"));
        response.writeHead(200, { "Content-Type": types[".js"], "Cache-Control": "no-store" });
        response.end("window.TRANSLATION = " + JSON.stringify({ language: "pl", texts: panel }) + ";");
        return;
    }
    const file = path.resolve(root, "." + name);
    if (!file.startsWith(root)) { response.writeHead(403); response.end(); return; }
    fs.readFile(file, (error, data) => {
        if (error) { response.writeHead(404); response.end("not found"); return; }
        response.writeHead(200, { "Content-Type": types[path.extname(file).toLowerCase()] || "application/octet-stream", "Cache-Control": "no-store" });
        response.end(data);
    });
}).listen(port, "127.0.0.1", () => console.log(`serving ${root} on http://127.0.0.1:${port}`));
