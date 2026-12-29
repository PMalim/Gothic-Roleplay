// Measuring, cutting and wrapping texts.
UiMeasured <- { count = 0, widths = {}, scales = {} };

UiFontProbe <- {
    text = "MMMMMMMMMMMMMMMMMMMM",
    widths = {
        ["FONT_DEFAULT.TGA"] = 299,
        ["FONT_OLD_10_WHITE_HI.TGA"] = 299,
        ["FONT_OLD_20_WHITE_HI.TGA"] = 539,
    },
};

function uiForgetMeasured() {
    UiMeasured.count = 0;
    UiMeasured.widths.clear();
    UiMeasured.scales.clear();
}

function uiFontScale(font) {
    if (!(font in UiMeasured.scales)) {
        local known = font in UiFontProbe.widths ? font : UiTheme.font;
        local width = uiRawTextWidth(UiFontProbe.text, known);
        local game = width > 0 ? width / UiFontProbe.widths[known].tofloat() : 1.0;
        UiMeasured.scales[font] <- Ui.scale / game;
    }

    return UiMeasured.scales[font];
}

function uiRawTextWidth(text, font) {
    if (text == "") {
        return 0;
    }

    if (!(font in UiMeasured.widths)) {
        UiMeasured.widths[font] <- {};
    }

    local known = UiMeasured.widths[font];
    if (text in known) {
        return known[text];
    }

    if (UiMeasured.count > 2000) {
        UiMeasured.count = 0;
        UiMeasured.widths.clear();
        UiMeasured.widths[font] <- {};
        known = UiMeasured.widths[font];
    }

    local before = textGetFont();
    textSetFont(font);
    local width = textWidthPx(text);
    textSetFont(before);
    known[text] <- width;
    UiMeasured.count++;
    return width;
}

function uiTextWidth(text, font, zoom = 1.0) {
    return (uiRawTextWidth(text, font) * uiFontScale(font) * zoom + 0.5).tointeger();
}

function uiEllipsis(text, font, width) {
    if (uiTextWidth(text, font) <= width) {
        return text;
    }

    local low = 0;
    local high = text.len();

    while (low < high) {
        local mid = (low + high + 1) / 2;
        if (uiTextWidth(text.slice(0, mid) + "...", font) <= width) {
            low = mid;
        } else {
            high = mid - 1;
        }
    }

    return low == 0 ? "" : text.slice(0, low) + "...";
}

function uiWrap(text, font, width) {
    local lines = [];
    local start = 0;

    while (true) {
        local end = text.find("\n", start);
        local paragraph = end == null ? text.slice(start) : text.slice(start, end);
        local line = "";

        foreach (word in split(paragraph, " ")) {
            local joined = line == "" ? word : line + " " + word;
            if (uiTextWidth(joined, font) <= width) {
                line = joined;
                continue;
            }

            if (line != "") {
                lines.append(line);
            }

            line = word;
            while (line.len() > 1 && uiTextWidth(line, font) > width) {
                local cut = line.len() - 1;
                while (cut > 1 && uiTextWidth(line.slice(0, cut), font) > width) {
                    cut--;
                }

                lines.append(line.slice(0, cut));
                line = line.slice(cut);
            }
        }

        lines.append(line);
        if (end == null) {
            return lines;
        }

        start = end + 1;
    }
}

function uiWrapEnd(text, start, end, font, width, zoom = 1.0) {
    local low = uiMin(start + 1, end);
    local high = end;

    while (low < high) {
        local mid = (low + high + 1) / 2;
        if (uiTextWidth(text.slice(start, mid), font, zoom) <= width) {
            low = mid;
        } else {
            high = mid - 1;
        }
    }

    if (low < end) {
        for (local i = low; i > start + 1; i--) {
            if (text[i - 1] == ' ') {
                return i;
            }
        }
    }

    return low;
}

function uiWrapRanges(text, font, width, zoom = 1.0) {
    local out = [];
    local start = 0;

    while (true) {
        local end = text.find("\n", start);
        if (end == null) {
            end = text.len();
        }

        local at = start;
        do {
            local stop = uiWrapEnd(text, at, end, font, width, zoom);
            out.append({ from = at, to = stop });
            at = stop;
        } while (at < end);

        if (end >= text.len()) {
            return out;
        }

        start = end + 1;
    }
}
