// Sizes shared by the parts of the inventory.
PlayerGridColumns <- 5;
PlayerGridRows <- 5;

function playerBox(large, medium, small, extra = null) {
    local options = {
        w = large,
        h = large,
        responsive = {
            medium = { w = medium, h = medium },
            small = { w = small, h = small },
        },
    };

    if (extra != null) {
        foreach (key, value in extra) {
            options[key] <- value;
        }
    }

    return options;
}

function playerGridHeight(tile, gap) {
    return PlayerGridRows * tile + (PlayerGridRows - 1) * gap + 6;
}
