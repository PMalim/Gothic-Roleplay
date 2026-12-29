// tr("English text") gives the text in the language of the server.
LangReady <- {};

function tr(text) {
    if (!(text in LangReady)) {
        LangReady[text] <- uiPl(text in LangTexts ? LangTexts[text] : text);
    }

    return LangReady[text];
}
