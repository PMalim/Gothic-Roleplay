// The sun and the moon moving over the horizon.
DaytimeSize <- 72;
DaytimeOrbit <- { x = 0.5, y = 0.69, across = 0.29, height = 0.41 };
DaytimeSunSize <- 0.27;
DaytimeMoonSize <- 0.17;
DaytimeHaloSize <- 0.44;

DaytimeGlow <- [134, 98, 70];
DaytimeSunNoon <- [186, 180, 164];
DaytimeSunLow <- [172, 128, 90];
DaytimeMoonlight <- [156, 158, 162];
DaytimeRing <- [200, 150, 60, 255];

class DaytimeDial extends UiElement {
    hour = 12.0;
    sky = null;
    glow = null;
    stars = null;
    halo = null;
    sun = null;
    moon = null;
    far = null;
    near = null;
    ring = null;

    function build() {
        sky = box(UiTheme.texSky);
        glow = box(UiTheme.texSkyGlow);
        stars = box(UiTheme.texSkyStars);
        halo = box(UiTheme.texHalo);
        moon = box(UiTheme.texMoon);
        sun = box(UiTheme.texSun);
        far = box(UiTheme.texHillsFar);
        near = box(UiTheme.texHillsNear);
        ring = box(UiTheme.texDialRing);
    }

    function prefW() {
        return uiPx(DaytimeSize);
    }

    function prefH(width) {
        return width;
    }

    function faded(color, strength) {
        return [color[0], color[1], color[2], (255 * strength + 0.5).tointeger()];
    }

    function drawLayer(layer, color) {
        layer.draw(rx, ry, rw, rh, color);
    }

    function drawBody(view, way, size, color) {
        if (way.strength <= 0) {
            view.hide();
            return;
        }

        local side = (rw * size + 0.5).tointeger();
        local x = rx + rw * (DaytimeOrbit.x + DaytimeOrbit.across * way.across);
        local y = ry + rh * (DaytimeOrbit.y - DaytimeOrbit.height * way.height);
        view.draw((x - side / 2.0 + 0.5).tointeger(), (y - side / 2.0 + 0.5).tointeger(), side, side, color);
    }

    function paint() {
        local now = daytimeSky(hour);
        local light = daytimeMix(DaytimeSunNoon, DaytimeSunLow, now.warmth);

        drawLayer(sky, now.sky);
        drawLayer(glow, faded(DaytimeGlow, now.glow * 0.8));
        drawLayer(stars, faded(DaytimeMoonlight, now.stars * 0.6));
        drawBody(halo, now.sun, DaytimeHaloSize, faded(light, uiClamp(now.sun.height * 1.6, 0.0, 0.3)));
        drawBody(moon, now.moon, DaytimeMoonSize, faded(DaytimeMoonlight, now.moon.strength));
        drawBody(sun, now.sun, DaytimeSunSize, faded(light, now.sun.strength));
        drawLayer(far, now.far);
        drawLayer(near, now.near);
        drawLayer(ring, DaytimeRing);
    }
}
