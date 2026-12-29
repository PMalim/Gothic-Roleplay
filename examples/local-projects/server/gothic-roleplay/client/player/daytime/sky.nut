// Colours and places of the sun and the moon at a given hour.
DaytimeSunrise <- 6.0;
DaytimeSunset <- 20.0;

DaytimeColors <- [
    { hour = 0.0, sky = [12, 13, 16], far = [13, 14, 16], near = [5, 5, 6] },
    { hour = 4.5, sky = [15, 16, 19], far = [15, 16, 18], near = [6, 6, 7] },
    { hour = 6.0, sky = [40, 38, 37], far = [27, 26, 25], near = [11, 10, 10] },
    { hour = 8.0, sky = [58, 59, 59], far = [36, 37, 37], near = [15, 15, 15] },
    { hour = 12.0, sky = [72, 73, 72], far = [44, 45, 44], near = [18, 18, 17] },
    { hour = 17.0, sky = [62, 61, 59], far = [38, 38, 36], near = [15, 15, 14] },
    { hour = 19.5, sky = [41, 37, 34], far = [27, 24, 22], near = [11, 10, 9] },
    { hour = 21.5, sky = [16, 17, 20], far = [16, 16, 18], near = [6, 6, 7] },
    { hour = 24.0, sky = [12, 13, 16], far = [13, 14, 16], near = [5, 5, 6] },
];

function daytimeMix(from, to, share) {
    local mixed = [255, 255, 255, 255];
    for (local i = 0; i < 3; i++) {
        mixed[i] = (from[i] + (to[i] - from[i]) * share + 0.5).tointeger();
    }

    return mixed;
}

function daytimeColors(hour) {
    local next = 1;
    while (DaytimeColors[next].hour < hour) {
        next++;
    }

    local from = DaytimeColors[next - 1];
    local to = DaytimeColors[next];
    local share = (hour - from.hour) / (to.hour - from.hour);

    return {
        sky = daytimeMix(from.sky, to.sky, share),
        far = daytimeMix(from.far, to.far, share),
        near = daytimeMix(from.near, to.near, share),
    };
}

function daytimeWay(hour, rise, set) {
    local lasts = set > rise ? set - rise : set - rise + 24.0;
    local since = hour - rise;
    if (since < (lasts - 24.0) / 2) {
        since += 24.0;
    } else if (since > (lasts + 24.0) / 2) {
        since -= 24.0;
    }

    local share = since / lasts;
    local angle = PI * share;
    local height = sin(angle);
    return {
        across = -cos(angle),
        height = height,
        strength = share > -0.25 && share < 1.25 ? uiClamp((height + 0.22) / 0.27, 0.0, 1.0) : 0.0,
    };
}

function daytimeSky(hour) {
    local sun = daytimeWay(hour, DaytimeSunrise, DaytimeSunset);
    local moon = daytimeWay(hour, DaytimeSunset, DaytimeSunrise);
    local low = uiClamp(1.0 - fabs(sun.height - 0.05) / 0.45, 0.0, 1.0);
    local colors = daytimeColors(hour);

    return {
        sky = colors.sky,
        far = colors.far,
        near = colors.near,
        sun = sun,
        moon = moon,
        glow = 0.12 + 0.88 * low * uiClamp((sun.height + 0.4) * 3, 0.0, 1.0),
        stars = uiClamp(-sun.height * 3.0 - 0.15, 0.0, 1.0),
        warmth = low,
    };
}
