// Page of the gallery: the scale and a preview of other screens.
function uiGalleryScreen(page) {
    page.add(UiText({
        text = tr("The scale is remembered on this computer. The preview shows the UI as on the chosen screen."),
        wrap = true,
    }));

    page.add(uiField(tr("Scale"), UiDropdown({
        items = [
            { text = "75%", value = 0.75 },
            { text = "100%", value = 1.0 },
            { text = "125%", value = 1.25 },
            { text = "150%", value = 1.5 },
            { text = "200%", value = 2.0 },
        ],
        selected = uiScaleIndex(),
        onChange = function(dropdown, index) {
            Ui.setUserScale(dropdown.value());
        },
    })));

    page.add(uiField(tr("Preview"), UiDropdown({
        items = [{ text = tr("real screen"), value = null }].extend(UiPreviewScreens.map(@(size) {
            text = size[0] + " x " + size[1],
            value = size,
        })),
        selected = Ui._preview == null ? 0 : -1,
        placeholder = tr("preview"),
        rows = 12,
        onChange = function(dropdown, index) {
            local size = index == 0 ? null : UiPreviewScreens[index - 1];
            if (size == null) {
                Ui.preview();
            } else {
                Ui.preview(size[0], size[1]);
            }
        },
    })));

    local views = page.add(UiRow({ wrap = true }));

    views.add(UiButton({
        text = tr("Inventory"),
        w = -1,
        onClick = @(button) Ui.toggle("demo.inventory"),
    }));

    views.add(UiButton({ text = "HUD", w = -1, onClick = @(button) Ui.toggle("demo.hud") }));
}

UiPreviewScreens <- [
    [800, 600],
    [1024, 768],
    [1280, 720],
    [1366, 768],
    [1600, 900],
    [1920, 1080],
    [2560, 1080],
    [2560, 1440],
    [3440, 1440],
    [3840, 2160],
];

function uiScaleIndex() {
    foreach (i, value in [0.75, 1.0, 1.25, 1.5, 2.0]) {
        if (fabs(value - Ui.userScale) < 0.01) {
            return i;
        }
    }

    return -1;
}
