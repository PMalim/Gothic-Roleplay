// Areas on the map: painting them, moving the points of the chosen one, drawing a new one and putting crops by clicking.
import { boxOf, middleOf } from "./shape.js";

const GRIP = 10;
const PLAIN = "#c8c8c8";
const ACCENT = "#60cdff";

/**
 * host: { areas(): [{ id, name, shape, color, isBorder }], circles(): [{ x, z, radius, name }], chosen(): draft or null,
 * changed(), choose(id), finish(points), stopped() }.
 */
export class AreaCanvas {
    /** Null, { kind: "draw", points } or { kind: "put", points, color, add(x, z), move(index, x, z), remove(index) }. */
    tool = null;

    constructor(map, host) {
        this.map = map;
        this.host = host;
        this.names = new WeakMap();
        this.keys = event => this.press(event);
        document.addEventListener("keydown", this.keys);
        map.layers.push(pen => this.paint(pen));
        map.handlers = {
            click: point => this.click(point),
            grab: point => this.grab(point),
            context: point => this.removeCorner(point),
            move: point => { this.pointer = point; },
        };
    }

    close() {
        document.removeEventListener("keydown", this.keys);
    }

    use(tool) {
        this.tool = tool;
        this.map.host.classList.toggle("picking", tool !== null);
    }

    show(shape) {
        const { left, right, bottom, top } = boxOf(shape);
        const scale = Math.min(this.map.width / (right - left + 1), this.map.height / (top - bottom + 1)) * 0.75;
        this.map.goTo((left + right) / 2, (bottom + top) / 2, Math.min(0.3, scale));
    }

    // ------------------------------------------------ the mouse and the keyboard
    near([x, z], point, reach = GRIP) {
        const one = this.map.toScreen(x, z);
        const other = this.map.toScreen(point.x, point.z);
        return Math.hypot(one.x - other.x, one.y - other.y) <= reach;
    }

    corner = (shape, point) => shape.findIndex(corner => this.near(corner, point));

    grab(point) {
        if (this.tool?.kind === "draw") return null;
        if (this.tool?.kind === "put") {
            const tool = this.tool;
            const index = tool.points().findIndex(([x, , z]) => this.near([x, z], point));
            if (index < 0) return null;
            let last = null;
            return { move: at => { last = at; tool.points()[index] = [Math.round(at.x), tool.points()[index][1], Math.round(at.z)]; }, drop: () => tool.move(index, last.x, last.z), click: () => tool.remove(index) };
        }

        const shape = this.host.chosen()?.area.json.shape;
        if (!shape) return null;
        let index = this.corner(shape, point);
        let isNew = false;
        if (index < 0) {
            index = this.sides(shape).findIndex(side => this.near(side, point, GRIP - 2)) + 1;
            isNew = index > 0;
            if (!isNew) return null;
        }
        return {
            move: at => {
                if (isNew) shape.splice(index, 0, [0, 0]);
                isNew = false;
                shape[index] = [Math.round(at.x), Math.round(at.z)];
                this.host.changed();
            },
        };
    }

    /** Middles of the edges: dragging one makes a new corner. */
    sides = shape => shape.map(([x, z], index) => {
        const next = shape[(index + 1) % shape.length];
        return [(x + next[0]) / 2, (z + next[1]) / 2];
    });

    click(point) {
        if (this.tool?.kind === "put") {
            this.tool.add(point.x, point.z);
        } else if (this.tool?.kind === "draw") {
            const { points } = this.tool;
            if (points.length >= 3 && this.near(points[0], point)) this.finish();
            else points.push([Math.round(point.x), Math.round(point.z)]);
        } else {
            this.host.choose(point.x, point.z);
        }
    }

    removeCorner(point) {
        const shape = this.host.chosen()?.area.json.shape;
        if (this.tool || !shape || shape.length <= 3) return;
        const index = this.corner(shape, point);
        if (index < 0) return;
        shape.splice(index, 1);
        this.host.changed();
    }

    press(event) {
        if (!this.tool || event.target.closest?.("dialog, input, textarea, select")) return;
        if (event.key === "Escape") this.host.stopped();
        else if (event.key === "Enter" && this.tool.kind === "draw") this.finish();
        else if (event.key === "Backspace" && this.tool.kind === "draw") this.tool.points.pop();
        else return;
        event.preventDefault();
    }

    finish() {
        if (this.tool.points.length >= 3) this.host.finish(this.tool.points);
    }

    // ------------------------------------------------ painting
    trace(pen, points, isClosed = true) {
        pen.beginPath();
        points.forEach(([x, z], index) => {
            const at = this.map.toScreen(x, z);
            if (index === 0) pen.moveTo(at.x, at.y);
            else pen.lineTo(at.x, at.y);
        });
        if (isClosed) pen.closePath();
    }

    dot(pen, x, z, radius, fill, edge = "#1a1a1a") {
        const at = this.map.toScreen(x, z);
        pen.beginPath();
        pen.arc(at.x, at.y, radius, 0, 7);
        pen.fillStyle = fill;
        pen.fill();
        pen.lineWidth = 1.5;
        pen.strokeStyle = edge;
        pen.stroke();
    }

    paint(pen) {
        const draft = this.host.chosen();
        for (const circle of this.host.circles()) this.paintCircle(pen, circle);
        for (const area of this.host.areas()) this.paintArea(pen, area, draft?.area.entry.id === area.id);
        if (draft) this.paintParts(pen, draft);
        if (draft && !this.tool) {
            const { shape } = draft.area.json;
            for (const [x, z] of this.sides(shape)) this.dot(pen, x, z, 3.5, "#1a1a1a", ACCENT);
            for (const [x, z] of shape) this.dot(pen, x, z, 6, "#ffffff", ACCENT);
        }
        if (this.tool?.kind === "draw") this.paintDrawing(pen, this.tool.points);
    }

    paintCircle(pen, { x, z, radius, name }) {
        const at = this.map.toScreen(x, z);
        pen.setLineDash([6, 6]);
        pen.beginPath();
        pen.arc(at.x, at.y, radius * this.map.scale, 0, 7);
        pen.lineWidth = 1.2;
        pen.strokeStyle = "#ffffff80";
        pen.stroke();
        pen.setLineDash([]);
        if (radius * this.map.scale > 24) this.map.label(pen, name, at.x, at.y);
    }

    paintArea(pen, { name, shape, color = PLAIN, isBorder }, isChosen) {
        this.trace(pen, shape);
        pen.fillStyle = color + (isChosen ? "30" : isBorder ? "18" : "38");
        pen.fill();
        pen.lineWidth = isChosen ? 2.5 : isBorder ? 2 : 1.5;
        pen.strokeStyle = isChosen ? ACCENT : color;
        pen.stroke();
        const { left, right, top } = boxOf(shape);
        if ((right - left) * this.map.scale < 40) return;
        // The name of a border stands at its upper edge, so it does not cover what lies inside.
        const middle = isBorder ? { x: (left + right) / 2, z: top } : this.middle(shape);
        const at = this.map.toScreen(middle.x, middle.z);
        this.map.label(pen, name, at.x, at.y + (isBorder ? 20 : 4), isChosen);
    }

    middle(shape) {
        const key = JSON.stringify(shape);
        const known = this.names.get(shape);
        if (known?.key === key) return known.middle;
        const middle = middleOf(shape);
        this.names.set(shape, { key, middle });
        return middle;
    }

    paintParts(pen, { crops, jobs, area }) {
        for (const crop of crops) for (const [x, , z] of crop.json.points ?? []) this.dot(pen, x, z, this.tool?.points?.() === crop.json.points ? 5.5 : 3.5, "#8fd16a");
        const { left, right, bottom, top } = boxOf(area.json.shape);
        for (const job of jobs) {
            for (const [x, , z] of job.json.points ?? []) {
                if (x >= left && x <= right && z >= bottom && z <= top) this.dot(pen, x, z, 5, "#e0a040");
            }
        }
    }

    paintDrawing(pen, points) {
        const drawn = this.pointer ? [...points, [this.pointer.x, this.pointer.z]] : points;
        this.trace(pen, drawn);
        pen.fillStyle = ACCENT + "28";
        pen.fill();
        this.trace(pen, drawn, false);
        pen.lineWidth = 2;
        pen.strokeStyle = ACCENT;
        pen.stroke();
        points.forEach(([x, z], index) => this.dot(pen, x, z, index === 0 ? 8 : 5, index === 0 ? ACCENT : "#ffffff", ACCENT));
    }
}
