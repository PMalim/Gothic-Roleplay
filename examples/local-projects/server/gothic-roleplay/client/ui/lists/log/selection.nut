// Selected text.
function UiLog::before(first, second) {
    return first.id < second.id || (first.id == second.id && first.at < second.at);
}

function UiLog::selectedRange(entry) {
    if (start == null) {
        return null;
    }

    local first = before(start, finish) ? start : finish;
    local last = first == start ? finish : start;

    if (entry.id < first.id || entry.id > last.id) {
        return null;
    }

    return {
        from = entry.id == first.id ? first.at : 0,
        to = entry.id == last.id ? last.at : entry.text.len(),
    };
}

function UiLog::selection() {
    if (start == null || (start.id == finish.id && start.at == finish.at)) {
        return "";
    }

    local out = null;
    foreach (entry in entries) {
        local range = selectedRange(entry);
        if (range != null) {
            local part = entry.text.slice(range.from, range.to);
            out = out == null ? part : out + "\n" + part;
        }
    }

    return out == null ? "" : out;
}

function UiLog::select(from, to) {
    start = from;
    finish = to;
    repaint();
}

function UiLog::selectAll() {
    if (entries.len() > 0) {
        local last = entries.top();
        select({ id = entries[0].id, at = 0 }, { id = last.id, at = last.text.len() });
    }
}

function UiLog::deselect() {
    if (start != null) {
        start = null;
        finish = null;
        repaint();
    }
}

function UiLog::pointAt(px, py) {
    local all = rows();
    if (all.len() == 0) {
        return null;
    }

    local offset = py - ry;
    local index = top + (offset < 0 ? -1 : offset / linePx());
    if (index >= all.len()) {
        local last = all.top();
        return { id = last.entry.id, at = last.to };
    }

    local row = all[uiMax(0, index)];
    for (local i = row.from; i < row.to; i++) {
        local middle = widthOf(row.entry, row.from, i) + widthOf(row.entry, row.from, i + 1);
        if (px - rx < middle / 2) {
            return { id = row.entry.id, at = i };
        }
    }

    return { id = row.entry.id, at = row.to };
}

function UiLog::entryOf(id) {
    foreach (entry in entries) {
        if (entry.id == id) {
            return entry;
        }
    }

    return null;
}

function UiLog::selectWord(point) {
    local text = entryOf(point.id).text;
    local stops = " \n";
    local from = point.at;
    local to = point.at;

    while (from > 0 && stops.find(text.slice(from - 1, from)) == null) {
        from--;
    }

    while (to < text.len() && stops.find(text.slice(to, to + 1)) == null) {
        to++;
    }

    select({ id = point.id, at = from }, { id = point.id, at = to });
}
