// The code of the pages holds texts in English, TEXTS.JS brings { language, texts } made from lang/<language>.json (docs/translation.md).
(() => {
    "use strict";

    const { language = "en", texts = {} } = window.TRANSLATION ?? {};
    const find = text => Object.hasOwn(texts, text) ? texts[text] : text;

    // tr("Hello") or tr`Hello ${name}`, whose key is "Hello {0}".
    window.tr = (text, ...values) => {
        if (!Array.isArray(text)) return find(text);
        const key = text.reduce((whole, part, index) => `${whole}{${index - 1}}${part}`);
        return find(key).replace(/\{(\d)\}/g, (hole, index) => index < values.length ? String(values[index]) : hole);
    };

    const ATTRIBUTES = ["title", "placeholder", "aria-label"];

    function translatePage() {
        const walker = document.createTreeWalker(document.documentElement, NodeFilter.SHOW_TEXT);
        while (walker.nextNode()) {
            const text = walker.currentNode.data.trim();
            if (text) walker.currentNode.data = walker.currentNode.data.replace(text, () => find(text));
        }
        for (const element of document.querySelectorAll(ATTRIBUTES.map(name => `[${name}]`).join())) {
            for (const name of ATTRIBUTES) {
                if (element.hasAttribute(name)) element.setAttribute(name, find(element.getAttribute(name)));
            }
        }
    }

    document.documentElement.lang = language;
    document.addEventListener("DOMContentLoaded", translatePage);
})();
