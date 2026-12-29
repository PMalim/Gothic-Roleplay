const { polygon, circle, line, path, cut } = require("./shapes.js");

const FLAME = [
    path("M33 3 C35 14 51 23 51 41 C51 53 43 61 32 61 C21 61 13 53 13 41 C13 32 18 28 20 20 C23 25 25 28 27 31 C26 20 27 11 33 3 Z"),
    cut(path("M33 28 C34 37 43 40 43 49 C43 55 38 58 32 58 C26 58 22 54 22 48 C22 42 29 39 33 28 Z")),
    path("M32 42 C33 47 38 49 38 53 C38 56 35 58 32 58 C29 58 27 56 27 53 C27 49 31 47 32 42 Z"),
];

const CORNER = [
    line(3, [2, 62], [2, 2], [62, 2]),
    path("M8 8 C24 8 34 12 44 8 C40 18 30 20 24 19 C27 24 26 32 19 44 C20 34 14 24 8 8 Z"),
    cut(path("M13 13 C20 14 26 16 31 15 C26 17 22 17 18 16 C19 21 20 25 19 30 C18 24 15 19 13 13 Z")),
    circle(53, 9, 2.6),
    circle(9, 53, 2.6),
];

function mapped(shapes, move) {
    return shapes.map(shape => shape.kind === "circle"
        ? { ...shape, ...Object.fromEntries(move([shape.x, shape.y]).map((value, i) => ["xy"[i], value])) }
        : { ...shape, points: shape.points.map(move) });
}

function scaled(shapes, factor, dx, dy) {
    return mapped(shapes, ([x, y]) => [x * factor + dx, y * factor + dy]).map(shape => ({
        ...shape,
        r: shape.r * factor,
        width: shape.width * factor,
    }));
}

function rays(count, from, to) {
    return Array.from({ length: count }, (_, i) => {
        const angle = (i * 2 * Math.PI) / count;
        const spin = ([x, y]) => [
            32 + x * Math.cos(angle) - y * Math.sin(angle),
            32 + x * Math.sin(angle) + y * Math.cos(angle),
        ];
        const middle = (from + to) / 2;
        return polygon(...[[-1.6, -from], [-2, -middle], [0.6, -to], [1.4, -middle], [1.6, -from]].map(spin));
    });
}

const EMBLEM = [
    ...rays(16, 24.5, 31.5),
    circle(32, 32, 24.5),
    cut(circle(32, 32, 23.4)),
    circle(32, 32, 21.8),
    cut(circle(32, 32, 21.2)),
    ...scaled(FLAME, 0.56, 14, 13.5),
];

module.exports = {
    NPCB_FLAME: FLAME,
    NPCB_EMBLEM: { size: 256, shapes: EMBLEM },
    NPCB_CORNER_A: CORNER,
    NPCB_CORNER_B: mapped(CORNER, ([x, y]) => [64 - x, y]),
    NPCB_CORNER_C: mapped(CORNER, ([x, y]) => [64 - x, 64 - y]),
    NPCB_CORNER_D: mapped(CORNER, ([x, y]) => [x, 64 - y]),
    NPCB_ALL: [8, 25, 42].flatMap(y =>
        [8, 25, 42].map(x => polygon([x, y], [x + 14, y], [x + 14, y + 14], [x, y + 14]))
    ),
    NPCB_SWORD: [
        path("M57 6 Q58 24 45 33 L27 46 L18 37 L31 25 Q36 14 57 6 Z"),
        line(5, [14, 34], [30, 50]),
        line(6, [21, 43], [8, 56]),
        circle(8, 56, 4.5),
    ],
    NPCB_HELMET: [
        path("M32 4 Q54 10 54 34 L52 56 L40 60 L36 60 L36 38 L48 32 L48 27 L36 30 L32 28 L28 30 L16 27 L16 32 L28 38 L28 60 L24 60 L12 56 L10 34 Q10 10 32 4 Z"),
    ],
    NPCB_METEOR: [
        circle(43, 21, 14),
        line(5, [28, 27], [9, 46]),
        line(5, [33, 34], [15, 58]),
        line(5, [40, 39], [31, 58]),
    ],
    NPCB_APPLE: [
        path("M32 22 C22 13 8 19 8 35 C8 49 19 60 26 60 C30 60 30 58 32 58 C34 58 34 60 38 60 C45 60 56 49 56 35 C56 19 42 13 32 22 Z"),
        path("M33 17 C33 8 40 4 49 4 C49 13 42 17 33 17 Z"),
        cut(path("M16 34 C16 28 20 25 24 25 C20 29 19 33 20 38 Z")),
    ],
    NPCB_FLASK: [
        path("M26 14 L38 14 L38 26 C50 30 56 38 56 46 C56 55 49 60 32 60 C15 60 8 55 8 46 C8 38 14 30 26 26 Z"),
        polygon([22, 4], [42, 4], [42, 11], [22, 11]),
        cut(path("M16 44 C17 38 21 35 26 33 C22 38 21 42 21 47 Z")),
    ],
    NPCB_SCROLL: [
        path("M14 6 L48 6 L48 44 L40 44 L40 14 Q40 11 37 11 L14 11 Z"),
        path("M12 15 L36 15 L36 48 L22 48 Q18 48 18 44 L12 44 Z"),
        path("M22 52 L54 52 Q54 60 46 60 L16 60 Q8 60 8 50 L16 50 Q17 52 22 52 Z"),
        path("M52 6 Q60 6 60 14 L60 20 L52 20 Z"),
    ],
    NPCB_BAG: [
        path("M24 23 L40 23 C52 30 58 41 56 51 C55 58 50 60 32 60 C14 60 9 58 8 51 C6 41 12 30 24 23 Z"),
        path("M18 4 L25 9 L32 4 L39 9 L46 4 L40 17 L24 17 Z"),
    ],
    NPCB_ARM: [
        path("M8 28 L18 8 L30 6 L34 13 L26 20 L30 30 C36 22 50 21 56 32 C60 42 57 52 50 56 L16 56 C10 56 7 52 7 46 Z"),
        cut(line(2.5, [30, 31], [34, 40])),
    ],
    NPCB_TARGET: [
        circle(32, 32, 28),
        cut(circle(32, 32, 23)),
        circle(32, 32, 17),
        cut(circle(32, 32, 12)),
        circle(32, 32, 6),
    ],
    NPCB_COINS: [
        path("M8 14 Q14 4 24 8 L54 36 Q60 46 52 54 Q44 60 36 54 L10 28 Q5 22 8 14 Z"),
        cut(line(2.5, [18, 34], [30, 14])),
        cut(line(2.5, [26, 42], [39, 22])),
        cut(line(2.5, [34, 50], [48, 30])),
    ],
    NPCB_SHIELD: [
        path("M32 4 L56 12 L54 36 Q50 52 32 60 Q14 52 10 36 L8 12 Z"),
        cut(path("M32 12 L32 52 Q19 45 17 34 L16 17 Z")),
    ],
    NPCB_DROP: [path("M32 4 C40 18 52 28 52 42 C52 54 43 60 32 60 C21 60 12 54 12 42 C12 28 24 18 32 4 Z")],
    NPCB_DIAMOND: [polygon([32, 2], [62, 32], [32, 62], [2, 32])],
    NPCB_DIAMOND_LINE: [
        polygon([32, 2], [62, 32], [32, 62], [2, 32]),
        cut(polygon([32, 15], [49, 32], [32, 49], [15, 32])),
    ],
    NPCB_POINTER: [polygon([2, 16], [62, 16], [32, 48])],
};
