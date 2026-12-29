// The tree editor (F4): a CEF page and its messages.
NpcbEditor <- { browser = null, visible = false, toggledAt = 0, restarts = 0, chat = true };

function npcbEditorHud(on) {
    setHudMode(HUD_FOCUS_NAME, on ? HUD_MODE_DEFAULT : HUD_MODE_HIDDEN);

    if (!on) {
        NpcbEditor.chat = chatIsShown();
        chatShow(false);
    } else if (NpcbEditor.chat) {
        chatShow(true);
    }
}

function npcbEditorCreate() {
    if (NpcbEditor.browser != null) {
        return true;
    }

    if (!("Browser" in getroottable())) {
        print(
            "[editor] no client CEF module (config: <module src=\"CEF.dll\" type=\"client\" />)"
        );

        return false;
    }

    try {
        NpcbEditor.browser = Browser(0, 0, 8192, 8192, "cef://bt-editor.html");
    } catch (error) {
        print("[editor] cannot create the browser: " + error);
        NpcbEditor.browser = null;
        return false;
    }

    NpcbEditor.browser.visible = false;
    CSharpCef.attach(NpcbEditor.browser);

    NpcbEditor.browser.onLoad = function(status) {
        if (status < 0 || status >= 400) {
            print(
                "[editor] cef://bt-editor.html did not load ("
                    + status
                    + "): is BT_EDITOR.ZIP in scripts.xml?"
            );
        }
    };

    NpcbEditor.browser.onRenderProcessTerminated = function(status) {
        print("[editor] the page process has ended (" + status + ")");
        local wasVisible = NpcbEditor.visible;
        npcbEditorRelease();
        CSharpCef.attach(null);
        NpcbEditor.browser = null;

        if (wasVisible && NpcbEditor.restarts++ < 3) {
            setTimer(
                function() {
                    npcbEditorShow(true);
                },
                1000,
                1
            );
        }
    };

    return true;
}

function npcbEditorRelease() {
    if (!NpcbEditor.visible) {
        return;
    }

    NpcbEditor.visible = false;
    npcbCamStop();
    npcbEditorHud(true);
    setCursorVisible(false);
    disableControls(false);
}

function npcbEditorShow(on) {
    if (on && (lobbyIsOpen() || !npcbEditorCreate())) {
        return;
    }

    if (NpcbEditor.browser == null || NpcbEditor.visible == on) {
        return;
    }

    NpcbEditor.toggledAt = getTickCount();
    if (on) {
        Ui.closeAll();
        NpcbEditor.visible = true;
        NpcbEditor.browser.visible = true;
        setCursorVisible(true);
        disableControls(true);
        npcbEditorHud(false);
        npcbCamStart();

        try {
            Browser.setActive(NpcbEditor.browser);
        } catch (error) {
            print("[editor] setActive: " + error);
        }
    } else {
        npcbEditorRelease();
        NpcbEditor.browser.visible = false;
    }

    try {
        NpcbEditor.browser.call("bteVisible", on);
    } catch (error) {}
}

function npcbEditorHide() {
    if (getTickCount() - NpcbEditor.toggledAt < 200) {
        return;
    }

    npcbEditorShow(false);
}

function npcbEditorPageReady() {
    if (NpcbEditor.browser == null) {
        return;
    }

    try {
        NpcbEditor.browser.call("bteVisible", NpcbEditor.visible);
    } catch (error) {}
}

addEventHandler("onKeyDown", function(key) {
    // Esc with the editor open must not open the game menu; the page decides what Esc closes
    // (palette, dialog, editor).
    if (key == KEY_ESCAPE && NpcbEditor.visible) {
        cancelEvent();
        return;
    }

    if (key != KEY_F4) {
        return;
    }

    if (isConsoleOpen() || chatInputIsOpen()) {
        return;
    }

    // The page may handle the same F4 itself (focus in the browser): one toggle per key press.
    if (getTickCount() - NpcbEditor.toggledAt < 200) {
        return;
    }

    npcbEditorShow(!NpcbEditor.visible);
});

CSharpProtocol.on(NpcEditorMessage, function(message) {
    npcbEditorShow(message.open);
});
