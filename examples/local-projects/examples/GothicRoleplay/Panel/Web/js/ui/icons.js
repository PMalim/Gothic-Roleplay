// Line icons 16 × 16 in the colour of the text.
const NS = "http://www.w3.org/2000/svg";
const shapes = {
    menu: "M2 4h12M2 8h12M2 12h12",
    map: "M1.5 3.5l4-1.5 5 2 4-1.5v10l-4 1.5-5-2-4 1.5zM5.5 2v10M10.5 4v10",
    area: "M3 4.500L10 2.500l3.500 6L9 13.500l-6.500-2zM3 4.500h.010M10 2.500h.010M13.500 8.500h.010M9 13.500h.010M2.500 11.500h.010",
    people: "M6 7.5a2.5 2.5 0 100-5 2.5 2.5 0 000 5zM1.5 13.5c0-2.5 2-4 4.500-4s4.500 1.500 4.500 4M10.500 2.800a2.500 2.500 0 010 4.500M12 9.800c1.600.600 2.500 1.900 2.500 3.700",
    person: "M8 8a3 3 0 100-6 3 3 0 000 6zM2.500 14c0-3 2.500-4.500 5.500-4.500s5.500 1.500 5.500 4.500",
    template: "M2 2.500h12v11H2zM2 6h12M6 6v7.500",
    steps: "M2 3h2M6.500 3H14M2 8h2M6.500 8H14M2 13h2M6.500 13H14",
    tree: "M6 2h4v3H6zM1.500 11h4v3h-4zM10.500 11h4v3h-4zM8 5v3M3.500 11V8h9v3",
    flag: "M3 14.500V2M3 2.500h9l-2 3 2 3H3",
    talk: "M2 2.500h12v8.500H7l-3 3v-3H2zM5 5.500h6M5 8h4",
    hammer: "M9 6.500L3 12.500a1.400 1.400 0 002 2l6-6M7.500 3.500L10 1.500l4.500 4.500-2 2.500z",
    bottle: "M6.500 1.500h3M7 1.500v4L4 9.500v3.500a1.500 1.500 0 001.500 1.500h5A1.500 1.500 0 0012 13V9.500L9 5.500v-4M4 10h8",
    home: "M2 7.500L8 2l6 5.500M3.500 6.500V14h9V6.500M6.500 14v-4h3v4",
    basket: "M1.500 6.500h13l-1.500 7.500H3zM4.500 6.500L7 2M11.500 6.500L9 2M6 9v2.500M10 9v2.500",
    scales: "M8 1.500v12.500M4.500 14h7M3 4h10M3 4L1 9h4zM13 4l-2 5h4zM1 9a2 2 0 004 0M11 9a2 2 0 004 0",
    history: "M8 4.500V8l2.500 1.500M2.500 8a5.500 5.500 0 101.800-4.100L2.500 5.500M2.500 2.500v3h3",
    code: "M5.500 4L1.500 8l4 4M10.500 4l4 4-4 4",
    chevron: "M6 3.500L10.500 8 6 12.500",
    down: "M3.500 6L8 10.500 12.500 6",
    lower: "M8 2.500v11M4 9.500l4 4 4-4",
    upper: "M8 13.500v-11M4 6.500l4-4 4 4",
    close: "M3.500 3.500l9 9M12.500 3.500l-9 9",
    add: "M8 2.500v11M2.500 8h11",
    trash: "M2.500 4h11M6 4V2.500h4V4M4 4l.7 10h6.600L12 4M6.700 6.500v5M9.300 6.500v5",
    copy: "M5.500 5.500h8v8h-8zM10.500 5.500v-3h-8v8h3",
    rename: "M10.500 2.500l3 3-8 8H2.500v-3z",
    pin: "M8 14.500S13 10 13 6.500a5 5 0 00-10 0C3 10 8 14.500 8 14.500zM8 8.200a1.700 1.700 0 100-3.400 1.700 1.700 0 000 3.400z",
};

export function icon(name) {
    const svg = document.createElementNS(NS, "svg");
    for (const [key, value] of Object.entries({ viewBox: "0 0 16 16", class: "icon", fill: "none", stroke: "currentColor", "stroke-width": "1.2", "stroke-linecap": "round", "stroke-linejoin": "round", "aria-hidden": "true" })) svg.setAttribute(key, value);
    const path = document.createElementNS(NS, "path");
    path.setAttribute("d", shapes[name]);
    svg.append(path);
    return svg;
}
