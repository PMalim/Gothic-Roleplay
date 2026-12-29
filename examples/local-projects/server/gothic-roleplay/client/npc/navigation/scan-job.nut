// Scans the terrain with rays, row after row.
NpcbScan <- {
    job = null,
    budgetMs = 10,
    slope = 0.62,
    head = 175.0,
    step = 45.0,
    maxLayers = 14,
    heights = [35.0, 50.0, 65.0, 80.0, 95.0, 110.0, 125.0],
    solid =
        TRACERAY_STAT_POLY
        | TRACERAY_POLY_NORMAL
        | TRACERAY_VOB_IGNORE_NO_CD_DYN
        | TRACERAY_VOB_IGNORE_CHARACTER
        | TRACERAY_VOB_IGNORE_PROJECTILES,
};

class NpcbScanJob {
    id = 0;
    x = 0.0;
    z = 0.0;
    top = 0.0;
    bottom = 0.0;
    cell = 25.0;
    width = 0;
    height = 0;
    row = 0;
    column = 0;
    linking = false;
    current = null;
    next = null;
    links = null;
    rays = 0;
    workMs = 0;

    constructor(message) {
        id = message.id;
        x = message.x;
        z = message.z;
        top = message.top;
        bottom = message.bottom;
        cell = message.cell.tofloat();
        width = message.width;
        height = message.height;
        next = [];
        row = -1;
    }

    function centerX(columnIndex) {
        return x + (columnIndex + 0.5) * cell;
    }

    function centerZ(rowIndex) {
        return z + (rowIndex + 0.5) * cell;
    }

    function ray(ox, oy, oz, dx, dy, dz, flags) {
        rays++;
        return GameWorld.traceRayNearestHit(Vec3(ox, oy, oz), Vec3(dx, dy, dz), flags);
    }

    function surfaces(columnIndex, rowIndex) {
        local px = centerX(columnIndex);
        local pz = centerZ(rowIndex);
        local from = top;
        local found = [];
        local above = null;
        local flags = NpcbScan.solid | TRACERAY_POLY_IGNORE_TRANSP;

        for (local guard = 0; guard < 40; guard++) {
            if (from <= bottom || found.len() >= NpcbScan.maxLayers) {
                break;
            }

            local hit = ray(px, from, pz, 0.0, bottom - from, 0.0, flags);
            if (hit == null) {
                break;
            }

            local y = hit.intersect.y;
            if (
                hit.normal.y >= NpcbScan.slope
                && (above == null || above - y >= NpcbScan.head)
                && ray(px, y + 5.0, pz, 0.0, NpcbScan.head - 5.0, 0.0, flags) == null
            ) {
                found.append(y);
            }

            above = y;
            from = (y < from ? y : from) - 5.0;
        }

        return found;
    }

    function link(px, pz, y, column, nx, nz) {
        local best = -1;
        local gap = NpcbScan.step;

        foreach (index, other in column) {
            local difference = fabs(other - y);
            if (difference <= gap) {
                best = index;
                gap = difference;
            }
        }

        if (best < 0) {
            return 0;
        }

        local rise = column[best] - y;
        foreach (index, lift in NpcbScan.heights) {
            local hit = index % 2 == 0
                ? ray(px, y + lift, pz, nx - px, rise, nz - pz, NpcbScan.solid)
                : ray(nx, y + rise + lift, nz, px - nx, -rise, pz - nz, NpcbScan.solid);

            if (hit != null) {
                return 0;
            }
        }

        return best + 1;
    }

    function advance() {
        if (!linking) {
            next.append(row + 1 < height ? surfaces(column, row + 1) : []);
            if (++column < width) {
                return false;
            }

            column = 0;
            if (row < 0) {
                current = next;
                next = [];
                row = 0;
                return false;
            }

            linking = true;
            links = [];
            return false;
        }

        local px = centerX(column);
        local pz = centerZ(row);

        foreach (y in current[column]) {
            local east = column + 1 < width
                ? link(px, pz, y, current[column + 1], px + cell, pz)
                : 0;

            local north = row + 1 < height ? link(px, pz, y, next[column], px, pz + cell) : 0;
            links.append(east | (north << 4));
        }

        if (++column < width) {
            return false;
        }

        column = 0;
        linking = false;
        flush();
        current = next;
        next = [];
        return ++row >= height;
    }

    function flush() {
        local counts = [];
        local heights = [];

        foreach (found in current) {
            counts.append(found.len());
            foreach (y in found) {
                heights.append((y < 0 ? y - 0.5 : y + 0.5).tointeger());
            }
        }

        CSharpProtocol.send(NavScanRowMessage(id, row, counts, heights, links));
    }
}
