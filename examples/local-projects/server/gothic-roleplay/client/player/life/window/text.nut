// The server writes buttons as "action|caption" and fields as "caption|longest text".
function lifePair(line) {
    local at = line.find("|");
    return at == null
        ? { left = line, right = "" }
        : { left = line.slice(0, at), right = line.slice(at + 1) };
}

function lifePairs(lines) {
    return lines == "" ? [] : split(lines, "\n").map(lifePair);
}
