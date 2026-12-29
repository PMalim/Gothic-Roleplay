const polygon = (...points) => ({ kind: "polygon", points });
const circle = (x, y, r) => ({ kind: "circle", x, y, r });
const line = (width, ...points) => ({ kind: "line", width, points });
const path = text => ({ kind: "polygon", points: flatten(text) });
const cut = shape => ({ ...shape, cut: true });

function flatten(text) {
    const tokens = text.match(/[MLCQZ]|-?[\d.]+/g);
    const points = [];
    let command = "";
    let at = [0, 0];

    while (tokens.length > 0) {
        if (/[A-Z]/.test(tokens[0])) {
            command = tokens.shift();
        }

        if (command === "Z") {
            continue;
        }

        const count = { M: 1, L: 1, Q: 2, C: 3 }[command];
        const controls = [at];

        for (let i = 0; i < count; i++) {
            controls.push([Number(tokens.shift()), Number(tokens.shift())]);
        }

        const steps = count === 1 ? 1 : 16;
        for (let step = 1; step <= steps; step++) {
            points.push(bezier(controls, step / steps, count === 1));
        }

        at = controls[controls.length - 1];
    }

    return points;
}

function bezier(controls, t, straight) {
    if (straight) {
        return controls[1];
    }

    let level = controls;
    while (level.length > 1) {
        level = level.slice(1).map((point, i) => [
            level[i][0] + (point[0] - level[i][0]) * t,
            level[i][1] + (point[1] - level[i][1]) * t,
        ]);
    }

    return level[0];
}

module.exports = { polygon, circle, line, path, cut };
