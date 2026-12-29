// A field for one line of text.
class UiInput extends UiElement {
    text = "";
    placeholder = "";
    maxLength = 128;
    password = false;
    flat = false;
    filter = "";
    onChange = null;
    onSubmit = null;

    caret = 0;
    anchor = 0;
    from = 0;
    back = null;
    border = null;
    mark = null;
    label = null;
    bar = null;
    _blinkOn = true;
    _blinkAt = 0;
    _clickAt = 0;

    constructor(options = null) {
        interactive = true;
        focusable = true;
        wantsText = true;
        base.constructor(options);
        caret = anchor = text.len();
    }

    function prefW() {
        return uiPx(200);
    }

    function build() {
        back = flat ? box(UiTheme.texFill) : field();
        border = flat ? outline() : null;
        mark = box(UiTheme.texFill);
        label = glyphs(UiTheme.font);
        bar = box(UiTheme.texFill);
    }

    function dropReferences() {
        base.dropReferences();
        filter = "";
    }
}
