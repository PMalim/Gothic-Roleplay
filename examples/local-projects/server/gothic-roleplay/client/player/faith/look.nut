// How the window of each god looks. The keys are the styles of the server.
ShrineLooks <- {
    Innos = {
        sign = "NPCB_GOD_INNOS.TGA",
        ground = [30, 18, 11, 246],
        edge = [150, 92, 40, 255],
        bright = [255, 178, 84, 255],
        glow = [220, 104, 32],
        fill = [196, 112, 36, 255],
    },
    Adanos = {
        sign = "NPCB_GOD_ADANOS.TGA",
        ground = [11, 21, 27, 246],
        edge = [58, 112, 128, 255],
        bright = [136, 208, 220, 255],
        glow = [44, 128, 160],
        fill = [54, 128, 150, 255],
    },
    Beliar = {
        sign = "NPCB_GOD_BELIAR.TGA",
        ground = [22, 11, 18, 246],
        edge = [116, 38, 56, 255],
        bright = [224, 96, 104, 255],
        glow = [140, 20, 60],
        fill = [138, 34, 52, 255],
    },
};

function shrineLook(style) {
    return style in ShrineLooks ? ShrineLooks[style] : ShrineLooks.Innos;
}
