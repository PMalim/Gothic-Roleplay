// Small helpers: scaled pixels, limits, Polish letters and entries of lists.
function uiPx(value) {
    return (value * Ui.scale + 0.5).tointeger();
}

function uiClamp(value, low, high) {
    return value < low ? low : (value > high ? high : value);
}

function uiWeak(value) {
    return value != null ? value.weakref() : null;
}

function uiMax(a, b) {
    return a > b ? a : b;
}

function uiMin(a, b) {
    return a < b ? a : b;
}

UiPolish <- {
    [0x104] = 0xA5,
    [0x105] = 0xB9,
    [0x106] = 0xC6,
    [0x107] = 0xE6,
    [0x118] = 0xCA,
    [0x119] = 0xEA,
    [0x141] = 0xA3,
    [0x142] = 0xB3,
    [0x143] = 0xD1,
    [0x144] = 0xF1,
    [0xD3] = 0xD3,
    [0xF3] = 0xF3,
    [0x15A] = 0x8C,
    [0x15B] = 0x9C,
    [0x179] = 0x8F,
    [0x17A] = 0x9F,
    [0x17B] = 0xAF,
    [0x17C] = 0xBF,
};

function uiPl(text) {
    local out = "";
    local from = 0;
    local i = 0;
    local length = text.len();

    while (i < length - 1) {
        local lead = text[i] & 0xFF;
        local follow = text[i + 1] & 0xFF;

        if (lead >= 0xC3 && lead <= 0xC5 && (follow & 0xC0) == 0x80) {
            local code = ((lead & 0x1F) << 6) | (follow & 0x3F);
            if (code in UiPolish) {
                out += text.slice(from, i) + UiPolish[code].tochar();
                i += 2;
                from = i;
                continue;
            }
        }

        i++;
    }

    return from == 0 ? text : out + text.slice(from);
}

function uiItemText(item) {
    return typeof item == "table" ? item.text.tostring() : item.tostring();
}

function uiItemValue(item) {
    return typeof item == "table" && "value" in item ? item.value : item;
}
