// Draws the rows, also while they fade out.
function UiLog::animate(now) {
    if (_fadeEnd == null) {
        return;
    }

    if (now >= _fadeEnd) {
        _fadeEnd = null;
    }

    repaint();
}

function UiLog::faded(tint, share) {
    return share >= 1.0 ? tint : [tint[0], tint[1], tint[2], (tint[3] * share).tointeger()];
}

function UiLog::shareOf(entry) {
    return _fadeEnd == null ? 1.0 : uiClamp((getTickCount() - entry.bornAt).tofloat() / fadeTime, 0.0, 1.0);
}

function UiLog::addLine() {
    marks.append(box(UiTheme.texFill));
    heads.append(glyphs(UiTheme.font));
    bodies.append(glyphs(UiTheme.font));
}

function UiLog::hideLine(i) {
    marks[i].hide();
    heads[i].hide();
    bodies[i].hide();
}

function UiLog::paintLine(i, row, y) {
    local entry = row.entry;
    local cut = uiClamp(entry.cut, row.from, row.to);
    local bodyX = rx + widthOf(entry, row.from, cut);
    local share = shareOf(entry);

    heads[i].draw(rx, y, entry.text.slice(row.from, cut), faded(entry.headColor, share), zoom);
    bodies[i].draw(bodyX, y, entry.text.slice(cut, row.to), faded(entry.color, share), zoom);

    local range = quiet ? null : selectedRange(entry);
    if (range == null) {
        marks[i].hide();
        return;
    }

    local from = uiClamp(range.from, row.from, row.to);
    local to = uiClamp(range.to, row.from, row.to);

    marks[i].draw(
        rx + widthOf(entry, row.from, from),
        y,
        widthOf(entry, from, to),
        linePx(),
        UiTheme.select
    );
}

function UiLog::paint() {
    local all = rows();
    local count = page();
    top = sticky ? lastTop() : uiClamp(top, 0, lastTop());

    while (bodies.len() < count) {
        addLine();
    }

    for (local i = 0; i < bodies.len(); i++) {
        if (i < count && top + i < all.len()) {
            paintLine(i, all[top + i], ry + i * linePx());
        } else {
            hideLine(i);
        }
    }

    if (quiet) {
        scrollbar.hide();
        return;
    }

    scrollbar.draw(
        rx + rw - uiPx(UiTheme.scrollbar),
        ry,
        uiPx(UiTheme.scrollbar),
        count * linePx(),
        all.len(),
        count,
        top
    );
}
