// A label with a control next to it.
function uiField(caption, control, captionWidth = 120, stackBelow = 300) {
    local row = UiRow({ stackBelow = stackBelow });
    row.add(UiText({ text = caption, w = captionWidth }));
    row.add(control);
    return row;
}
