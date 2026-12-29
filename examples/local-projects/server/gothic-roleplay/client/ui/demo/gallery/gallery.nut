// The gallery of all controls (F8).
Ui.view("demo.gallery", function(tab) {
    local window = UiWindow({
        title = tr("Native UI: controls"),
        w = 560,
        resizable = true,
        minW = 300,
        minH = 240,
    });

    local tabs = window.add(UiTabs());
    uiGalleryForm(tabs.page(tr("Form")));
    uiGalleryMore(tabs.page(tr("Other")));
    uiGalleryLists(tabs.page(tr("Lists")));
    uiGalleryScreen(tabs.page(tr("Screen")));

    if (tab != null) {
        tabs.selected = tab;
    }

    local bottom = window.add(UiRow());
    bottom.add(UiSpacer());

    bottom.add(UiButton({
        text = tr("Close"),
        primary = true,
        w = 130,
        onClick = function(button) {
            Ui.closeView("demo.gallery");
        },
    }));

    return window;
});

addEventHandler("onKeyDown", function(key) {
    if (key != KEY_F8 || isConsoleOpen() || chatInputIsOpen()) {
        return;
    }

    if ("NpcbEditor" in getroottable() && NpcbEditor.visible) {
        return;
    }

    if (Ui.opened("demo.gallery") != null) {
        Ui.preview();
        Ui.closeAll();
        Ui.closeView("demo.hud");
    } else {
        Ui.open("demo.gallery");
    }
});
