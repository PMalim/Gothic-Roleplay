const { polygon, circle, line, path, cut } = require("./shapes.js");

const SIZE = 128;
const CENTER = 32;
const RADIUS = 27.5;
const HORIZON = 44;

const smooth = value => {
    const t = Math.min(1, Math.max(0, value));
    return t * t * (3 - 2 * t);
};
const disc = (x, y, radius = RADIUS) => smooth((radius - Math.hypot(x - CENTER, y - CENTER)) / 0.7 + 0.5);
const inDisc = shapes => ({ size: SIZE, shapes, mask: disc });

const rays = Array.from({ length: 12 }, (_, i) => {
    const angle = (i * Math.PI) / 6;
    const at = (radius, turn) => [32 + radius * Math.cos(angle + turn), 32 + radius * Math.sin(angle + turn)];
    return polygon(at(19, -0.13), at(i % 2 ? 25 : 30, 0), at(19, 0.13));
});

const STARS = [[16, 24, 0.9], [21, 14, 0.7], [28, 21, 0.6], [30, 10, 0.9], [38, 16, 0.7], [44, 11, 0.6], [47, 22, 0.9], [53, 28, 0.6], [11, 32, 0.6], [36, 28, 0.6], [23, 31, 0.5], [51, 17, 0.5]];
const pine = (x, y, height) => [
    polygon([x, y - height], [x + height * 0.24, y - height * 0.45], [x - height * 0.24, y - height * 0.45]),
    polygon([x, y - height * 0.7], [x + height * 0.34, y], [x - height * 0.34, y]),
];

module.exports = {
    NPCB_SKY: inDisc([circle(32, 32, 32)]),
    NPCB_SKY_GLOW: { size: SIZE, alpha: (x, y) => disc(x, y) * Math.pow(smooth(1 - Math.abs(y - HORIZON) / 27), 1.3) },
    NPCB_SKY_STARS: inDisc(STARS.map(star => circle(...star))),
    NPCB_SUN: { size: 64, shapes: [circle(32, 32, 16), ...rays] },
    NPCB_MOON: { size: 64, shapes: [circle(32, 32, 25), cut(circle(43, 26, 21))] },
    NPCB_HALO: { size: 64, alpha: (x, y) => Math.pow(smooth(1 - Math.hypot(x - 32, y - 32) / 32), 1.6) },
    NPCB_HILLS_FAR: inDisc([path("M0 47 C6 41 11 38 17 43 C22 46 25 37 31 36 C38 35 40 44 46 43 C52 42 56 40 64 45 L64 64 L0 64 Z")]),
    NPCB_HILLS_NEAR: inDisc([
        path("M0 48 C10 44 18 49 27 48 C36 47 45 44 64 49 L64 64 L0 64 Z"),
        ...pine(12, 49, 11),
        ...pine(17.5, 50, 8),
        ...pine(51, 48, 10),
        polygon([37, 39], [38.4, 39], [38.4, 40.4], [39.8, 40.4], [39.8, 39], [41.2, 39], [41.2, 40.4], [42.6, 40.4], [42.6, 39], [44, 39], [44, 50], [37, 50]),
    ]),
    NPCB_DIAL_RING: {
        size: SIZE,
        shapes: [
            circle(32, 32, 31.2),
            cut(circle(32, 32, 28.8)),
            circle(32, 32, 28),
            cut(circle(32, 32, 27.2)),
        ],
    },
};
