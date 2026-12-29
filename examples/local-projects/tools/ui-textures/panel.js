const SIZE = 512;

function random(x, y, period, seed) {
    const wrappedX = ((x % period) + period) % period;
    const wrappedY = ((y % period) + period) % period;
    let value = Math.imul(wrappedX + seed * 131, 374761393) + Math.imul(wrappedY + 7, 668265263);
    value = Math.imul(value ^ (value >>> 13), 1274126177);
    return ((value ^ (value >>> 16)) >>> 0) / 0xffffffff;
}

function smoothNoise(x, y, cells, seed) {
    const gridX = (x / SIZE) * cells;
    const gridY = (y / SIZE) * cells;
    const left = Math.floor(gridX);
    const top = Math.floor(gridY);
    const ease = t => t * t * (3 - 2 * t);
    const dx = ease(gridX - left);
    const dy = ease(gridY - top);
    const mix = (a, b, t) => a + (b - a) * t;

    return mix(
        mix(random(left, top, cells, seed), random(left + 1, top, cells, seed), dx),
        mix(random(left, top + 1, cells, seed), random(left + 1, top + 1, cells, seed), dx),
        dy
    );
}

function pixel(x, y) {
    const patches = smoothNoise(x, y, 5, 1) * 0.6 + smoothNoise(x, y, 13, 2) * 0.4;
    const grain = smoothNoise(x, y, 60, 3) * 0.6 + smoothNoise(x, y, 170, 4) * 0.4;
    const edge = Math.min(x, y, SIZE - 1 - x, SIZE - 1 - y) / (SIZE / 2);
    const burn = Math.min(1, 0.5 + Math.pow(edge, 0.55) * 0.75);
    const light = (0.72 + patches * 0.45 + (grain - 0.5) * 0.3) * burn;
    const across = (x / SIZE - 0.5) * 1.5;
    const ember = Math.exp(-(across * across * 4 + Math.pow((SIZE - y) / SIZE, 2) * 7)) * burn;

    const dirt = Math.max(0, smoothNoise(x, y, 7, 5) * 0.65 + smoothNoise(x, y, 29, 6) * 0.35 - 0.42) * 1.7;

    return [
        Math.min(255, 27 * light + 13 * dirt * burn + 34 * ember),
        Math.min(255, 28 * light + 5 * dirt * burn + 11 * ember),
        Math.min(255, 30 * light - 4 * dirt * burn),
    ];
}

module.exports = { SIZE, pixel };
