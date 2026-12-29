// Names of things the server knows by its own words.
export const attitudes = { friend: tr("friendly"), neutral: tr("neutral"), cold: tr("distrustful"), hostile: tr("hostile"), attack: tr("attacks") };
export const speech = { say: tr("speech"), whisper: tr("whisper"), shout: tr("shout"), global: tr("global"), ooc: "OOC", admin: tr("panel") };
export const attributes = { Strength: tr("strength"), Dexterity: tr("dexterity"), MaxHealth: tr("health"), MaxMana: "mana" };

const date = new Intl.DateTimeFormat(document.documentElement.lang, { dateStyle: "short", timeStyle: "short" });
export const when = text => date.format(new Date(text));

export function duration(seconds) {
    const hours = Math.floor(seconds / 3600);
    const minutes = Math.floor(seconds % 3600 / 60);
    return hours > 0 ? `${hours} h ${minutes} min` : `${minutes} min`;
}

const plain = text => text.toLowerCase().normalize("NFD").replace(/[\u0300-\u036f]/g, "").replaceAll("ł", "l");
/** Search that ignores accents and letter case. */
export const matches = (query, ...texts) => texts.some(text => plain(String(text ?? "")).includes(plain(query)));
