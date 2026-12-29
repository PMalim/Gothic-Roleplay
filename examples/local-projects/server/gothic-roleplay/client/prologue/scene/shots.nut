// Shots of the camera: what it shows from "from" to "until" (milliseconds of the story). "see" gets the cast and the part
// of the shot that has passed, from 0 to 1.
PrologueShots <- [
    // From behind the hero: something lies on the road far below.
    {
        from = 0,
        until = 5000,
        function see(cast, part) {
            local hero = PrologueHeroAt;
            local away = prologueEase(part) * 90.0;
            prologueLook(
                prologuePoint(hero.x + 250.0 - away, hero.y + 235.0, hero.z + 230.0 - away),
                prologuePoint(PrologueWreckAt.x, PrologueWreckAt.y + 230.0, PrologueWreckAt.z)
            );
        }
    },
    // Closer, over the road.
    {
        from = 5000,
        until = 11000,
        function see(cast, part) {
            local way = prologueEase(part);
            prologueLook(
                prologueBlend(prologuePoint(47300.0, 3230.0, -19150.0), prologuePoint(45700.0, 3010.0, -20130.0), way),
                prologuePoint(44900.0, PrologueWreckAt.y + 70.0, -20480.0)
            );
        }
    },
    // The wolves over the horses.
    {
        from = 11000,
        until = 16000,
        function see(cast, part) {
            prologueLook(
                prologuePoint(44420.0 + part * 60.0, 2835.0, -20180.0 - part * 60.0),
                prologuePoint(44780.0, 2835.0, -20450.0)
            );
        }
    },
    // Hooves on the bridge.
    {
        from = 16000,
        until = 18600,
        function see(cast, part) {
            local captain = cast.riders[0].spot();
            prologueLook(prologuePoint(42250.0, 3140.0, -18900.0), prologuePoint(captain.x, captain.y + 60.0, captain.z));
        }
    },
    // The charge, seen from behind the wolves.
    {
        from = 18600,
        until = 22200,
        function see(cast, part) {
            prologueLook(
                prologuePoint(45480.0, 2985.0, -20620.0 + part * 120.0),
                prologuePoint(44650.0, 2850.0, -20270.0)
            );
        }
    },
    // It is over.
    {
        from = 22200,
        until = 26200,
        function see(cast, part) {
            local angle = 0.6 + part * 0.5;
            prologueLook(
                prologuePoint(44900.0 + sin(angle) * 1000.0, 3080.0, -20350.0 + cos(angle) * 1000.0),
                prologuePoint(44950.0, 2830.0, -20350.0)
            );
        }
    },
    // The captain comes for the hero.
    {
        from = 26200,
        until = 60000,
        function see(cast, part) {
            local hero = PrologueHeroAt;
            local captain = cast.riders[0].spot();
            prologueLook(
                prologuePoint(hero.x + 190.0, hero.y + 215.0, hero.z + 40.0),
                prologuePoint(captain.x, captain.y + 60.0, captain.z)
            );
        }
    },
];

// The view for when there is no scene to show.
function prologueWideShot() {
    PrologueShots[0].see(null, 0.0);
}

// During the conversation the camera turns to whoever speaks.
function prologueTalkShot(cast, isHero, seconds) {
    local hero = PrologueHeroAt;
    local drift = uiMin(40.0, seconds * 4.0);
    if (isHero) {
        prologueLook(
            prologuePoint(hero.x - 215.0 + drift * 0.5, hero.y + 185.0, hero.z + 25.0),
            prologuePoint(hero.x, hero.y + 160.0, hero.z)
        );
        return;
    }

    local captain = cast.riders[0].spot();
    prologueLook(
        prologuePoint(hero.x + 130.0 - drift, hero.y + 195.0, hero.z + 110.0),
        prologuePoint(captain.x, captain.y + 75.0, captain.z)
    );
}
