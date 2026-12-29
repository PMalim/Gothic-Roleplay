// The three channels of the chat: speech in character, global and out of character.
ChatChannels <- [
    {
        id = "ic",
        title = "IC",
        icon = UiTheme.texHood,
        hint = tr("Talk nearby, in character"),
        modes = [0, 1, 2],
        showsId = false,
    },
    {
        id = "global",
        title = tr("Global"),
        icon = UiTheme.texHorn,
        hint = tr("To all players on the server"),
        modes = [3],
        showsId = true,
    },
    {
        id = "ooc",
        title = "OOC",
        icon = UiTheme.texMask,
        hint = tr("Out of character, to players nearby"),
        modes = [4],
        showsId = true,
    },
];

function chatChannelOf(mode) {
    foreach (index, channel in ChatChannels) {
        if (channel.modes.find(mode.id) != null) {
            return index;
        }
    }

    return 0;
}
