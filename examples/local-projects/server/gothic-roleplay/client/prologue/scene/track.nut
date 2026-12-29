// A road made of points: gives the place after a number of centimetres, with corners cut smoothly.
class PrologueTrack {
    points = null;
    marks = null;
    length = 0.0;

    constructor(road) {
        points = road;
        marks = [0.0];
        for (local i = 1; i < points.len(); i++) {
            local dx = points[i][0] - points[i - 1][0];
            local dz = points[i][2] - points[i - 1][2];
            length += sqrt(dx * dx + dz * dz);
            marks.append(length);
        }
    }

    function sharp(distance) {
        local wanted = uiClamp(distance, 0.0, length);
        local i = 1;
        while (i < points.len() - 1 && marks[i] < wanted) {
            i++;
        }

        local span = uiMax(1.0, marks[i] - marks[i - 1]);
        local part = (wanted - marks[i - 1]) / span;
        local a = points[i - 1];
        local b = points[i];
        return [a[0] + (b[0] - a[0]) * part, a[1] + (b[1] - a[1]) * part, a[2] + (b[2] - a[2]) * part];
    }

    function at(distance, aside = 0.0) {
        local sum = [0.0, 0.0, 0.0];
        foreach (shift in [-220.0, -110.0, 0.0, 110.0, 220.0]) {
            local point = sharp(distance + shift);
            for (local i = 0; i < 3; i++) {
                sum[i] += point[i] / 5.0;
            }
        }

        local yaw = angleAt(distance);
        local radians = yaw * PI / 180.0;
        return { x = sum[0] + cos(radians) * aside, y = sum[1], z = sum[2] - sin(radians) * aside, angle = yaw };
    }

    function angleAt(distance) {
        local middle = uiClamp(distance, 0.0, length);
        local from = sharp(middle - 260.0);
        local to = sharp(middle + 260.0);
        return prologueYaw(to[0] - from[0], to[2] - from[2]);
    }
}

function prologueYaw(dx, dz) {
    local yaw = atan2(dx, dz) * 180.0 / PI;
    return yaw < 0.0 ? yaw + 360.0 : yaw;
}
