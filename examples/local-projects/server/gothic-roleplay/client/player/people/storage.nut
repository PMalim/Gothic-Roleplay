// Notes kept on this computer.
function playerTextEncode(text) {
    local out = "";

    foreach (char in text) {
        local code = char & 0xFF;
        out += code > 126 || code < 32 || code == '%' ? format("%%%02X", code) : code.tochar();
    }

    return out;
}

function playerTextDecode(text) {
    local out = "";

    for (local i = 0; i < text.len(); i++) {
        if (text[i] != '%' || i + 2 >= text.len()) {
            out += (text[i] & 0xFF).tochar();
            continue;
        }

        out += text.slice(i + 1, i + 3).tointeger(16).tochar();
        i += 2;
    }

    return out;
}

function playerStorageRead(key) {
    return LocalStorage.getItem("player." + key);
}

function playerStorageWrite(key, value) {
    LocalStorage.setItem("player." + key, value);
}

function playerStorageRemove(key) {
    LocalStorage.removeItem("player." + key);
}
