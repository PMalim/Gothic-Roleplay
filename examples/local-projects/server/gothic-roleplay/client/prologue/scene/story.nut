// What happens and when. The time is counted here from frames, so a long stutter does not skip half of the scene.
PrologueSettle <- 1500;
PrologueStrikeAhead <- 430.0;

class PrologueStory {
    cast = null;
    time = 0;
    frameAt = 0;
    events = null;
    victims = null;
    ended = false;
    arrived = false;
    talkingHero = false;
    talkedAt = 0;

    constructor(actors) {
        cast = actors;
        frameAt = getTickCount();
        time = -PrologueSettle;
        victims = [];
        plan();
    }

    function plan() {
        local wolves = cast.wolves;
        local riders = cast.riders;
        local sounds = cast.sounds;
        events = [
            [300, @(now) sounds.play("WOL_AMBIENT01.WAV", 0.5)],
            [6200, @(now) sounds.play("WAR_AMBIENT01.WAV", 0.6)],
            [11600, @(now) wolves[0].roar(now)],
            [11900, @(now) sounds.play("WAR_WARN01.WAV")],
            [13900, @(now) wolves[2].roar(now)],
            [14000, @(now) sounds.play("WAR_WARN02.WAV")],
            [12800, function(now) {
                foreach (rider in riders) {
                    rider.draw(true, now);
                }
            }],
            [14300, function(now) {
                foreach (rider in riders) {
                    rider.ride(PrologueGallop);
                }
            }],
            [18700, function(now) {
                foreach (wolf in wolves) {
                    wolf.hold("S_FISTRUN");
                    wolf.face(44147.0, -20197.0);
                }
                sounds.play("WAR_ATTACK01.WAV");
            }],
            [26000, function(now) {
                foreach (rider in riders) {
                    rider.draw(false, now);
                }
            }],
        ];

        // Who falls to whom.
        victims = [[riders[0], wolves[0]], [riders[1], wolves[1]], [riders[2], wolves[2]]];
    }

    function update(now) {
        local passed = uiClamp(now - frameAt, 0, 100);
        frameAt = now;
        time += passed;

        cast.update(now, passed / 1000.0);
        if (time < 0) {
            return;
        }

        while (events.len() > 0 && events[0][0] <= time) {
            local event = events[0];
            events.remove(0);
            event[1](now);
        }

        fight(now);
        if (time >= 26800 && !arrived) {
            approach(now);
        }

        if (arrived && cast.riders[0].isThere()) {
            ended = true;
        }

        look(now);
    }

    function fight(now) {
        for (local i = victims.len() - 1; i >= 0; i--) {
            local rider = victims[i][0];
            local wolf = victims[i][1];
            local place = getPlayerPosition(wolf.id);
            local spot = rider.spot();
            local dx = place.x - spot.x;
            local dz = place.z - spot.z;
            local gap = sqrt(dx * dx + dz * dz);
            local radians = spot.angle * PI / 180.0;
            local ahead = dx * sin(radians) + dz * cos(radians);

            if (victims[i].len() == 2 && gap < PrologueStrikeAhead) {
                victims[i].append(true);
                rider.strike(now);
                cast.sounds.play("WAR_ATTACK02.WAV", 0.8);
            } else if (victims[i].len() == 3 && ahead < 60.0) {
                wolf.die(now);
                cast.sounds.play("WAR_DIE01.WAV");
                victims.remove(i);
            }
        }
    }

    function approach(now) {
        if (arrived) {
            return;
        }

        arrived = true;
        cast.riders[0].draw(false, now);
        cast.riders[0].follow(PrologueLastWay, PrologueCanter);
    }

    function look(now) {
        if (ended) {
            prologueTalkShot(cast, talkingHero, (now - talkedAt) / 1000.0);
            return;
        }

        foreach (shot in PrologueShots) {
            if (time < shot.until) {
                shot.see(cast, (time - shot.from) / (shot.until - shot.from).tofloat());
                return;
            }
        }

        ended = true;
    }

    function speak(isHero) {
        talkingHero = isHero;
        talkedAt = getTickCount();
    }

    // Everything as it would be at the end.
    function skip(now) {
        events.clear();
        victims.clear();
        time = uiMax(time, 30000);
        foreach (wolf in cast.wolves) {
            wolf.die(now);
        }

        foreach (rider in cast.riders) {
            rider.draw(false, now);
            rider.finish();
        }

        approach(now);
        cast.riders[0].finish();
        ended = true;
    }
}
