// The map of the world on a canvas: the picture of the terrain, markers, moving and zooming. Coordinates are in centimetres
// of the game (x, z).
import { get } from "../api.js";
import { h } from "../dom.js";

const CLOSEST = 0.35;
const NAMES_FROM = 0.045;
const HIT = 12;
const GLIDE = 1000;
let terrain = null;

/** The picture and the frame load once for the whole page. */
function loadTerrain() {
    terrain ??= get("map").then(({ frame }) => {
        if (!frame) return null;
        const picture = new Image();
        picture.src = "/api/map.png";
        return picture.decode().then(() => ({ frame, picture }));
    }).catch(() => (terrain = null));
    return terrain;
}

export class WorldMap {
    /**
     * handlers: click(point, marker), hover(marker), move(point), context(point) for the right button, grab(point): something
     * to drag instead of the map, { move(point), drop(), click() }.
     */
    constructor(host, handlers = {}) {
        this.host = host;
        this.handlers = handlers;
        this.canvas = h("canvas");
        this.pen = this.canvas.getContext("2d");
        this.position = h("div", { class: "map-at" });
        this.x = 18000;
        this.z = -5000;
        this.scale = 0.008;
        this.shift = { x: 0, y: 0 };
        this.markers = new Map();
        this.stops = [];
        /** Functions that paint over the terrain and under the characters. */
        this.layers = [];
        this.selected = null;
        this.followed = null;
        host.classList.add("map-host");
        host.append(this.canvas, this.position, h("div", { class: "map-tools" },
            h("button", { type: "button", title: tr("Zoom in"), "aria-label": tr("Zoom in"), onclick: () => this.zoom(1.6) }, "+"),
            h("button", { type: "button", title: tr("Zoom out"), "aria-label": tr("Zoom out"), onclick: () => this.zoom(1 / 1.6) }, "−")));
        this.listen();
        this.watcher = new ResizeObserver(() => this.resize());
        this.watcher.observe(host);
        loadTerrain().then(loaded => { this.terrain = loaded; });
        this.resize();
        const draw = now => {
            this.frameRequest = requestAnimationFrame(draw);
            this.draw(now);
        };
        this.frameRequest = requestAnimationFrame(draw);
    }

    close() {
        cancelAnimationFrame(this.frameRequest);
        this.watcher.disconnect();
        this.stopDrag();
    }

    resize() {
        const box = this.host.getBoundingClientRect();
        this.width = box.width;
        this.height = box.height;
        this.density = window.devicePixelRatio || 1;
        this.canvas.width = Math.round(box.width * this.density);
        this.canvas.height = Math.round(box.height * this.density);
    }

    /** list: { id, x, z, color, name, kind: "npc" | "player", isDead, isOwn, angle } */
    setMarkers(list) {
        const now = performance.now();
        const next = new Map();
        for (const item of list) {
            const old = this.markers.get(item.id);
            const from = old ? this.placeOf(old, now) : item;
            // A teleport jumps, a walk glides.
            const isWalk = old && Math.hypot(item.x - from.x, item.z - from.z) < 3000;
            next.set(item.id, { ...item, from: isWalk ? { x: from.x, z: from.z } : { x: item.x, z: item.z }, since: now });
        }
        this.markers = next;
    }

    placeOf(marker, now) {
        const part = Math.min(1, (now - marker.since) / GLIDE);
        return { x: marker.from.x + (marker.x - marker.from.x) * part, z: marker.from.z + (marker.z - marker.from.z) * part };
    }

    goTo(x, z, scale = Math.max(this.scale, 0.06)) {
        this.x = x;
        this.z = z;
        this.scale = scale;
    }

    zoom(factor, at = { x: this.width / 2 + this.shift.x, y: this.height / 2 + this.shift.y }) {
        const before = this.toWorld(at.x, at.y);
        const farthest = Math.min(this.width, this.height) / 260000;
        this.scale = Math.min(CLOSEST, Math.max(farthest, this.scale * factor));
        const after = this.toWorld(at.x, at.y);
        this.x += before.x - after.x;
        this.z += before.z - after.z;
    }

    pan(dx, dy) {
        this.followed = null;
        this.x -= dx / this.scale;
        this.z += dy / this.scale;
    }

    toScreen(x, z) {
        return { x: (x - this.x) * this.scale + this.width / 2 + this.shift.x, y: (this.z - z) * this.scale + this.height / 2 + this.shift.y };
    }

    toWorld(x, y) {
        return { x: (x - this.width / 2 - this.shift.x) / this.scale + this.x, z: this.z - (y - this.height / 2 - this.shift.y) / this.scale };
    }

    markerAt(x, y) {
        const now = performance.now();
        let best = null;
        let nearest = HIT;
        for (const marker of this.markers.values()) {
            const place = this.placeOf(marker, now);
            const spot = this.toScreen(place.x, place.z);
            const distance = Math.hypot(spot.x - x, spot.y - y) - (marker.kind === "player" ? 4 : 0);
            if (distance < nearest) {
                nearest = distance;
                best = marker;
            }
        }
        return best;
    }

    listen() {
        const canvas = this.canvas;
        const at = event => {
            const box = canvas.getBoundingClientRect();
            return { x: event.clientX - box.left, y: event.clientY - box.top };
        };
        canvas.addEventListener("wheel", event => {
            event.preventDefault();
            this.zoom(Math.exp(-event.deltaY * 0.0015), at(event));
        }, { passive: false });
        canvas.addEventListener("pointerdown", event => {
            if (event.button !== 0) return;
            canvas.setPointerCapture(event.pointerId);
            const point = at(event);
            this.held = this.handlers.grab?.(this.toWorld(point.x, point.y)) ?? null;
            this.drag = { x: event.clientX, y: event.clientY, moved: false };
        });
        canvas.addEventListener("pointermove", event => {
            const point = at(event);
            if (this.drag) {
                const dx = event.clientX - this.drag.x;
                const dy = event.clientY - this.drag.y;
                if (!this.drag.moved && Math.hypot(dx, dy) < 4) return;
                this.host.classList.add("turning");
                this.drag = { x: event.clientX, y: event.clientY, moved: true };
                if (this.held) this.held.move(this.toWorld(point.x, point.y));
                else this.pan(dx, dy);
                return;
            }
            const world = this.toWorld(point.x, point.y);
            const marker = this.markerAt(point.x, point.y);
            this.hovered = marker?.id ?? null;
            this.position.textContent = marker ? marker.name : `x ${Math.round(world.x)}, z ${Math.round(world.z)}`;
            this.handlers.hover?.(marker);
            this.handlers.move?.(world);
        });
        canvas.addEventListener("pointerup", event => {
            const isClick = this.drag && !this.drag.moved;
            const held = this.held;
            const wasDragged = this.drag?.moved;
            this.stopDrag();
            if (held && wasDragged) held.drop?.();
            if (held && isClick && held.click) {
                held.click();
                return;
            }
            if (!isClick) return;
            const point = at(event);
            this.handlers.click?.(this.toWorld(point.x, point.y), this.markerAt(point.x, point.y));
        });
        canvas.addEventListener("contextmenu", event => {
            if (!this.handlers.context) return;
            event.preventDefault();
            const point = at(event);
            this.handlers.context(this.toWorld(point.x, point.y));
        });
        canvas.addEventListener("pointercancel", () => this.stopDrag());
    }

    stopDrag() {
        this.drag = null;
        this.held = null;
        this.host.classList.remove("turning");
    }

    draw(now) {
        const pen = this.pen;
        const followed = this.markers.get(this.followed);
        if (followed) Object.assign(this, this.placeOf(followed, now));
        pen.setTransform(this.density, 0, 0, this.density, 0, 0);
        pen.clearRect(0, 0, this.width, this.height);
        this.drawTerrain(pen);
        for (const paint of this.layers) paint(pen);
        this.drawStops(pen);
        const shown = [...this.markers.values()].sort((a, b) => (a.kind === "player") - (b.kind === "player") || (a.id === this.selected) - (b.id === this.selected));
        for (const marker of shown) this.drawMarker(pen, marker, now);
    }

    drawTerrain(pen) {
        if (!this.terrain) return;
        const { frame, picture } = this.terrain;
        const corner = this.toScreen(frame.left, frame.bottom + frame.height * frame.cellSize);
        const size = frame.cellSize * this.scale;
        pen.imageSmoothingQuality = "high";
        pen.drawImage(picture, corner.x, corner.y, frame.width * size, frame.height * size);
    }

    /** Miejsca z planu dnia: { x, z, text } */
    drawStops(pen) {
        pen.font = "12px Segoe UI, sans-serif";
        for (const [index, stop] of this.stops.entries()) {
            const spot = this.toScreen(stop.x, stop.z);
            pen.beginPath();
            pen.arc(spot.x, spot.y, 9, 0, 7);
            pen.fillStyle = "#1a1a1ad0";
            pen.fill();
            pen.lineWidth = 1.5;
            pen.strokeStyle = "#60cdff";
            pen.stroke();
            pen.textAlign = "center";
            pen.fillStyle = "#60cdff";
            pen.fillText(String(index + 1), spot.x, spot.y + 4);
            if (stop.text) this.label(pen, stop.text, spot.x, spot.y + 23);
        }
    }

    drawMarker(pen, marker, now) {
        const place = this.placeOf(marker, now);
        const spot = this.toScreen(place.x, place.z);
        if (spot.x < -80 || spot.y < -40 || spot.x > this.width + 80 || spot.y > this.height + 40) return;
        const isPlayer = marker.kind === "player";
        const isChosen = marker.id === this.selected || marker.id === this.hovered;
        const radius = isPlayer ? 7 : Math.min(6, 2.6 + this.scale * 40) + (isChosen ? 1.5 : 0);
        pen.globalAlpha = marker.isDead ? 0.4 : 1;
        pen.beginPath();
        if (isPlayer) {
            const turn = (marker.angle ?? 0) * Math.PI / 180;
            for (const [index, side] of [0, 2.5, -2.5].entries()) {
                const x = spot.x + Math.sin(turn + side) * radius * 1.4;
                const y = spot.y - Math.cos(turn + side) * radius * 1.4;
                if (index === 0) pen.moveTo(x, y); else pen.lineTo(x, y);
            }
            pen.closePath();
        } else pen.arc(spot.x, spot.y, radius, 0, 7);
        pen.fillStyle = isPlayer ? "#ff8a3c" : marker.color;
        pen.fill();
        pen.lineWidth = isChosen || marker.isOwn ? 2 : 1;
        pen.strokeStyle = isChosen ? "#ffffff" : marker.isOwn ? "#60cdff" : "#1a1a1a";
        pen.stroke();
        if (isPlayer || isChosen || this.scale >= NAMES_FROM) this.label(pen, marker.name, spot.x, spot.y - radius - 7, isPlayer);
        pen.globalAlpha = 1;
    }

    label(pen, text, x, y, isStrong = false) {
        pen.font = `${isStrong ? "600 13px" : "12px"} Segoe UI, sans-serif`;
        pen.textAlign = "center";
        pen.lineWidth = 3;
        pen.strokeStyle = "#1a1a1ad0";
        pen.strokeText(text, x, y);
        pen.fillStyle = isStrong ? "#ffffff" : "#f0f0f0";
        pen.fillText(text, x, y);
    }
}

export const npcMarker = npc => ({ id: "n" + npc.i, x: npc.x, z: npc.z, color: npc.color, name: npc.name, kind: "npc", isDead: !npc.isAlive, isOwn: npc.isOwn, npc });
export const playerMarker = player => ({ id: "p" + player.id, x: player.x, z: player.z, name: player.name, angle: player.angle, kind: "player", isDead: !player.isAlive, player });
