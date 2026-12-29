const { polygon, circle, line, path, cut } = require("./shapes.js");

module.exports = {
    // Speech in character: a hooded stranger.
    NPCB_HOOD: [
        path("M32 2 C47 8 55 22 55 38 L61 61 L3 61 L9 38 C9 22 17 8 32 2 Z"),
        cut(path("M32 15 C42 19 47 29 46 39 C45 48 38 54 32 56 C26 54 19 48 18 39 C17 29 22 19 32 15 Z")),
        polygon([21, 33], [30, 38], [29, 42], [22, 39]),
        polygon([43, 33], [34, 38], [35, 42], [42, 39]),
    ],
    // The whole server: a signal horn.
    NPCB_HORN: [
        path("M62 32 C56 60 20 64 2 38 C4 34 7 34 9 36 C22 46 36 34 37 5 Z"),
        cut(line(4, [31, 21], [55, 47])),
        line(5, [34, 4], [63, 34]),
        line(3, [13, 34], [24, 12], [40, 6]),
    ],
    // Out of character: a mask taken off.
    NPCB_MASK: [
        path("M7 7 C21 14 43 14 57 7 C62 33 52 54 32 62 C12 54 2 33 7 7 Z"),
        cut(path("M12 24 C19 20 26 25 29 33 C21 37 13 34 12 24 Z")),
        cut(path("M52 24 C45 20 38 25 35 33 C43 37 51 34 52 24 Z")),
        cut(path("M18 52 C25 40 39 40 46 52 C39 47 25 47 18 52 Z")),
    ],
    NPCB_BADGE: { size: 64, shapes: [circle(32, 32, 30.5)] },
    NPCB_BADGE_RING: { size: 64, shapes: [circle(32, 32, 31.6), cut(circle(32, 32, 28.2))] },
};
