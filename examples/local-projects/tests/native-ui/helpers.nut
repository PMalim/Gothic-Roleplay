Test <- { passed = 0, failed = 0 };

function check(name, ok) {
    if (ok) {
        Test.passed++;
    } else {
        Test.failed++;
        print("NUI FAIL " + name);
    }
}

function frame(ms = 16) {
    Fake.now += ms;
    fire("onRender");
}

function moveTo(x, y) {
    Fake.cursor = { x = x, y = y };
    frame();
}

function press(x, y) {
    moveTo(x, y);
    Fake.button = true;
    fire("onMouseDown", MOUSE_BUTTONLEFT);
}

function release() {
    Fake.button = false;
    fire("onMouseUp", MOUSE_BUTTONLEFT);
    frame();
}

function clickAt(x, y) {
    press(x, y);
    release();
    Fake.now += 500;
    frame();
}

function click(element) {
    clickAt(element.rx + element.rw / 2, element.ry + element.rh / 2);
}

// The button with this tag, so that tests press it the way a player does.
function buttonOf(parent, tag, skip = 0) {
    local found = [];
    collectButtons(parent, tag, found);
    return found[skip];
}

function collectButtons(parent, tag, found) {
    foreach (child in parent.children) {
        if (child instanceof UiFlatButton && child.tag == tag) {
            found.append(child);
        }

        if ("children" in child && child.children != null) {
            collectButtons(child, tag, found);
        }
    }
}

function tap(key, char = null) {
    Fake.down[key] <- true;
    local cancelled = fire("onKeyDown", key);

    if (char != null) {
        fire("onKeyInput", key, char);
    }

    delete Fake.down[key];
    fire("onKeyUp", key);
    frame();
    return cancelled;
}

function type(text) {
    foreach (char in text) {
        fire("onKeyInput", 0, char);
    }

    frame();
}

function visibleViews() {
    return Fake.views.filter(@(i, view) view != null && view.visible);
}

function dump(name) {
    local list = visibleViews();
    list.sort(@(first, second) first.zIndex <=> second.zIndex);

    foreach (view in list) {
        local kind = view instanceof Label ? "L" : (view instanceof ItemRender ? "I" : "S");
        local what = kind == "L" ? view.font : (kind == "I" ? view.instance : view.file);
        local hex = "";

        if (kind == "L") {
            foreach (char in view.text) {
                hex += format("%02x", char & 0xFF);
            }
        }

        print(
            "NUI VIEW "
                + [
                    name,
                    kind,
                    view.x,
                    view.y,
                    view.w,
                    view.h,
                    view.color.r,
                    view.color.g,
                    view.color.b,
                    view.color.a,
                    what,
                    kind == "L" ? view.sx * Fake.fontScale : 1,
                    kind == "S" ? view.uv : (hex == "" ? "-" : hex),
                ].reduce(@(first, second) first + "|" + second)
        );
    }
}

function finish(body) {
    try {
        body();
    } catch (error) {
        Test.failed++;
        print("NUI FAIL wyjatek: " + error);

        for (local i = 2; i < 6; i++) {
            local frame = getstackinfos(i);
            if (frame) {
                print("NUI  " + frame.src + ":" + frame.line + " " + frame.func);
            }
        }
    }

    print("NUI DONE " + Test.passed + " ok, " + Test.failed + " failed");
}

function lookAt(id, name, x = 4096, y = 4096) {
    local cancelled = fire("onRenderFocus", 0, id, x, y, name);
    local projector = FakeProjector.last;
    if (projector != null) {
        projector.onVisibilityChange(true);
        projector.onUpdate({ x = x * Fake.screen.x / 8192.0, y = y * Fake.screen.y / 8192.0 }, 300.0);
    }

    return cancelled;
}
