// Reads the particle effects of the game from PARTICLEFX.DAT and tells which of them play without an end.
const fs = require("fs");

const TYPE = { float: 1, int: 2, string: 3, class: 4, function: 5, prototype: 6, instance: 7 };
const CLASS_VARIABLE = 4;
const OP = { return: 60, call: 61, callExternal: 62, pushInt: 64, pushVariable: 65, pushInstance: 67, assignString: 70, assignFloat: 73, assignInt: 9, jump: 75, jumpIf: 76, setInstance: 80, pushArray: 245 };
const WITH_ADDRESS = new Set([OP.call, OP.callExternal, OP.pushInt, OP.pushVariable, OP.pushInstance, OP.jump, OP.jumpIf, OP.setInstance]);

function readScript(file) {
    const data = fs.readFileSync(file);
    let at = 1;
    const int = () => data.readInt32LE((at += 4) - 4);
    const line = () => {
        const start = at;
        while (data[at] !== 10) {
            at++;
        }

        return data.toString("latin1", start, at++).replace(/^\xff/, "");
    };

    const count = int();
    at += 4 * count;
    const symbols = [];
    for (let i = 0; i < count; i++) {
        const symbol = { name: int() ? line() : "" };
        at += 4;
        const bits = int();
        const elements = bits & 0xfff;
        symbol.type = (bits >> 12) & 15;
        const flags = (bits >> 16) & 63;
        at += 20;
        if (!(flags & CLASS_VARIABLE)) {
            readContent(symbol, elements);
        }

        symbol.parent = int();
        symbols.push(symbol);
    }

    function readContent(symbol, elements) {
        if (symbol.type === TYPE.float) {
            symbol.values = Array.from({ length: elements }, () => data.readFloatLE((at += 4) - 4));
        } else if (symbol.type === TYPE.int) {
            symbol.values = Array.from({ length: elements }, int);
        } else if (symbol.type === TYPE.string) {
            symbol.values = Array.from({ length: elements }, line);
        } else if (symbol.type >= TYPE.class) {
            symbol.address = int();
        }
    }

    int();
    return { symbols, code: data.subarray(at) };
}

// The bodies of effects only set fields: a value, a field, an assignment.
function fieldsOf(script, address) {
    const fields = {};
    const stack = [];
    let at = address;
    while (at < script.code.length) {
        const op = script.code[at++];
        if (op === OP.return) {
            return fields;
        }

        let value = 0;
        if (WITH_ADDRESS.has(op) || op === OP.pushArray) {
            value = script.code.readInt32LE(at);
            at += op === OP.pushArray ? 5 : 4;
        }

        if (op === OP.pushInt) {
            stack.push({ value });
        } else if (op === OP.pushVariable || op === OP.pushInstance || op === OP.pushArray) {
            stack.push({ symbol: script.symbols[value] });
        } else if (op === OP.assignInt || op === OP.assignFloat || op === OP.assignString) {
            const target = stack.pop();
            const source = stack.pop();
            const name = target.symbol.name.split(".")[1];
            fields[name] = source.symbol ? source.symbol.values?.[0] : op === OP.assignFloat ? asFloat(source.value) : source.value;
        } else if (op === OP.call) {
            Object.assign(fields, fieldsOf(script, value));
        }
    }

    return fields;
}

function asFloat(bits) {
    const buffer = Buffer.alloc(4);
    buffer.writeInt32LE(bits);
    return buffer.readFloatLE(0);
}

/** Every effect: name, texture, colour at birth and whether it goes on for ever. */
function readParticles(file) {
    const script = readScript(file);
    return script.symbols
        .filter(symbol => symbol.type === TYPE.instance && symbol.address > 0 && symbol.name)
        .map(symbol => {
            const fields = fieldsOf(script, symbol.address);
            return {
                name: symbol.name,
                texture: String(fields.VISNAME_S ?? "").toUpperCase(),
                color: String(fields.VISTEXCOLORSTART_S ?? "").split(/\s+/).map(Number),
                perSecond: fields.PPSVALUE ?? 0,
                isEndless: fields.PPSISLOOPING === 1 && (fields.PPSVALUE ?? 0) > 0,
            };
        });
}

module.exports = { readParticles, readScript, fieldsOf };
