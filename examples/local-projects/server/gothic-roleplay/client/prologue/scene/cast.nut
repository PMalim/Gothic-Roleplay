// Everybody and everything in the scene. Whatever was made is in "all", so leave() takes away also half of a cast.
class PrologueCast {
    all = null;
    riders = null;
    wolves = null;
    sounds = null;

    constructor() {
        all = [];
        riders = [];
        wolves = [];
        sounds = keep(PrologueSounds());
    }

    function keep(part) {
        all.append(part);
        return part;
    }

    function enter(captain) {
        placeHero();
        keep(PrologueWreck());
        foreach (place in PrologueDeadHorses) {
            keep(PrologueBeast(place, "S_DEAD"));
        }

        local coachman = keep(PrologueActor("", "PC_HERO"));
        setPlayerVisual(coachman.id, "HUM_BODY_NAKED0", 1, "HUM_HEAD_BALD", 58);
        giveItem(coachman.id, Item("ITAR_VLK_L"), 1);
        equipItem(coachman.id, Item("ITAR_VLK_L"));
        coachman.stand(PrologueCoachman.x, PrologueCoachman.z, PrologueWreckAt.y + 11.0, PrologueCoachman.angle);
        coachman.hold("S_DEAD");

        foreach (i, place in PrologueWolves) {
            wolves.append(keep(PrologueBeast(place, i < 2 ? "T_EAT" : "S_FISTRUN")));
        }

        foreach (i, look in ProloguePaladins) {
            riders.append(keep(PrologueRider(i, i == 0 ? captain : "")));
        }
    }

    function placeHero() {
        local hero = PrologueHeroAt;
        setPlayerPosition(heroId, hero.x, prologueGround(hero.x, hero.z, hero.y) + 100.0, hero.z);
        setPlayerAngle(heroId, prologueYaw(PrologueWreckAt.x - hero.x, PrologueWreckAt.z - hero.z), false);
        setPlayerOnFloor(heroId);
        setPlayerVisualAlpha(heroId, 1.0);
    }

    function update(now, seconds) {
        foreach (part in all) {
            if (part instanceof PrologueRider) {
                part.update(now, seconds);
            } else if (part instanceof PrologueActor) {
                part.update(now);
            }
        }
    }

    function leave() {
        foreach (part in all) {
            try {
                part.leave();
            } catch (error) {
                print("Prologue: something stayed in the scene: " + error);
            }
        }

        all.clear();
        riders.clear();
        wolves.clear();
    }
}
