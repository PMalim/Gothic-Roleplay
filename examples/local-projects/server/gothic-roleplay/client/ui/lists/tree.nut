// A list with branches to unfold.
class UiTree extends UiList {
    nodes = null;
    onToggle = null;
    arrows = null;
    depths = null;

    constructor(options = null) {
        nodes = [];
        arrows = [];
        depths = [];
        base.constructor(options);
        flatten();
    }

    function dropReferences() {
        base.dropReferences();
        nodes = [];
    }

    function isNodeOpen(node) {
        return "open" in node && node.open;
    }

    function hasChildren(node) {
        return "children" in node && node.children.len() > 0;
    }

    function flatten() {
        items = [];
        depths = [];
        walk(nodes, 0);
    }

    function walk(list, depth) {
        foreach (node in list) {
            items.append(node);
            depths.append(depth);

            if (hasChildren(node) && isNodeOpen(node)) {
                walk(node.children, depth + 1);
            }
        }
    }

    function setNodes(list) {
        nodes = list;
        selected = -1;
        over = -1;
        flatten();
        repaint();
    }

    function indentPx(index) {
        return uiPx(18 + 16 * depths[index]);
    }

    function paint() {
        base.paint();
        while (arrows.len() < page()) {
            arrows.append(box(UiTheme.texRight));
        }

        local size = uiPx(12);
        foreach (i, arrow in arrows) {
            local index = first + i;
            if (i >= page() || index >= items.len() || !hasChildren(items[index])) {
                arrow.hide();
                continue;
            }

            arrow.texture(isNodeOpen(items[index]) ? UiTheme.texDown : UiTheme.texRight);

            arrow.draw(
                rx + insetPx() + indentPx(index) - uiPx(13),
                ry + insetPx() + headPx() + i * rowPx() + (rowPx() - size) / 2,
                size,
                size,
                UiTheme.field
            );
        }
    }

    function toggleAt(index) {
        local node = items[index];
        local chosen = selected >= 0 ? items[selected] : null;

        if (!hasChildren(node)) {
            return;
        }

        node.open <- !isNodeOpen(node);
        flatten();
        selected = chosen != null ? items.find(chosen) : -1;

        if (selected == null) {
            selected = index;
        }

        repaint();
        if (onToggle != null) {
            local handler = onToggle;
            handler(this, node);
        }
    }

    function pressed(px, py) {
        local row = bar.contains(px, py) && bar.needed() ? -1 : rowAt(px, py);
        if (row >= 0 && hasChildren(items[row]) && px < rx + insetPx() + indentPx(row) + uiPx(3)) {
            toggleAt(row);
            return;
        }

        base.pressed(px, py);
    }

    function activate() {
        if (selected >= 0 && onActivate == null) {
            toggleAt(selected);
        } else {
            base.activate();
        }
    }

    function key(code) {
        if (selected >= 0 && code == KEY_RIGHT) {
            if (hasChildren(items[selected]) && !isNodeOpen(items[selected])) {
                toggleAt(selected);
            } else {
                select(selected + 1);
            }

            return true;
        }

        if (selected >= 0 && code == KEY_LEFT) {
            if (hasChildren(items[selected]) && isNodeOpen(items[selected])) {
                toggleAt(selected);
                return true;
            }

            for (local i = selected - 1; i >= 0; i--) {
                if (depths[i] < depths[selected]) {
                    select(i);
                    break;
                }
            }

            return true;
        }

        return base.key(code);
    }
}
