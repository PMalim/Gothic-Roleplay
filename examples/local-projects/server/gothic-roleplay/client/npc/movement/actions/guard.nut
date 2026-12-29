// Between blows: circles in front of the enemy and answers a swing with a parry or a jump back.
class BtGuardAction extends NpcAction {
    target = -1;
    distance = 350.0;
    millis = 1000;
    chance = 0;
    result = false;
    startedAt = 0;
    updatedAt = 0;
    heading = 0.0;
    side = 0;
    strafe = "";
    strafeAt = 0;
    probeAt = 0;
    turnedBack = false;
    swing = "";
    swingAt = 0;
    reactAt = 0;
    dodge = "";
    dodgeAt = 0;
    dodgeUntil = 0;

    constructor(target, distance, millis, chance) {
        this.target = target;
        this.distance = distance;
        this.millis = millis;
        this.chance = chance;
    }

    function onDeserialize(packet) {
        local target = packet.readInt16();
        local distance = packet.readFloat();
        local millis = packet.readUInt16();
        local chance = packet.readUInt8();
        return BtGuardAction(target, distance, millis, chance);
    }

    function getName() {
        return "BtGuardAction";
    }

    function getResult(npc_id) {
        return result;
    }

    function prefixOf(id) {
        local mode = getPlayerWeaponMode(id);
        return (mode != null && mode in NpcbAi.prefix) ? NpcbAi.prefix[mode] : "";
    }

    function onInit(npc_id) {
        if (getPlayerPosition(npc_id) == null || !isPlayerCreated(target)) {
            return false;
        }

        startedAt = getTickCount();
        updatedAt = startedAt;
        heading = getPlayerAngle(npc_id).tofloat();
        side = [-1, 0, 1][rand() % 3];
        return true;
    }

    function onUpdate(npc_id) {
        local now = getTickCount();
        local position = getPlayerPosition(npc_id);
        local goal = isPlayerCreated(target) ? getPlayerPosition(target) : null;
        if (position == null || goal == null) {
            return finish(npc_id, false);
        }

        turn(npc_id, position, goal, now);
        if (dodge != "") {
            local isOver = now >= dodgeUntil
                || (now - dodgeAt > NpcbGuardAi.startMillis && getPlayerAni(npc_id) != dodge);
            return isOver ? finish(npc_id, true) : false;
        }

        local away = getDistance2d(position.x, position.z, goal.x, goal.z);
        if (away > distance || now - startedAt >= millis) {
            return finish(npc_id, true);
        }

        watch(position, goal, away, now);
        if (reactAt != 0 && now >= reactAt) {
            reactAt = 0;
            react(npc_id, position, now);
        } else {
            circle(npc_id, position, now);
        }

        return false;
    }

    function turn(npc_id, position, goal, now) {
        local limit = NpcbGuardAi.turnRate * (now - updatedAt) / 1000.0;
        local diff = npcbAngleDiff(getVectorAngle(position.x, position.z, goal.x, goal.z), heading);
        updatedAt = now;
        heading += fabs(diff) <= limit ? diff : (diff > 0.0 ? limit : -limit);
        setPlayerAngle(npc_id, heading, false);
    }

    // Every swing is judged once, and the answer comes after a human delay.
    function watch(position, goal, away, now) {
        local animation = getPlayerAni(target);
        if (animation == null || animation.toupper().find("ATTACK") == null) {
            swing = "";
            return;
        }

        if (animation == swing && now - swingAt < NpcbGuardAi.sameSwing) {
            return;
        }

        swing = animation;
        swingAt = now;
        local toward = getVectorAngle(goal.x, goal.z, position.x, position.z);
        local isAimedHere = fabs(npcbAngleDiff(toward, getPlayerAngle(target).tofloat())) <= NpcbGuardAi.facing;
        if (reactAt == 0 && away <= NpcbGuardAi.danger && isAimedHere && rand() % 100 < chance) {
            reactAt = now + NpcbGuardAi.reactMin + rand() % NpcbGuardAi.reactSpread;
        }
    }

    function hasBlade(id) {
        local prefix = prefixOf(id);
        return prefix == "1H" || prefix == "2H";
    }

    function react(npc_id, position, now) {
        local radians = heading * PI / 180.0;
        local canJump = npcbStepIsSafe(position, -sin(radians), -cos(radians), NpcbGuardAi.back);
        local canParry = hasBlade(npc_id) && hasBlade(target);
        if (!canJump && !canParry) {
            return;
        }

        local isParry = canParry && (!canJump || rand() % 2 == 0);
        dodge = "T_" + prefixOf(npc_id) + (isParry ? "PARADE_0" : "JUMPB");
        dodgeAt = now;
        dodgeUntil = now + (isParry ? NpcbGuardAi.parryMillis : NpcbGuardAi.dodgeMillis);
        strafe = "";
        playAni(npc_id, dodge);
    }

    function circle(npc_id, position, now) {
        if (now >= probeAt) {
            probeAt = now + NpcbGuardAi.probeEvery;
            choosePath(position);
        }

        local wanted = side == 0 ? "" : "T_" + prefixOf(npc_id) + "RUNSTRAFE" + (side > 0 ? "R" : "L");
        if (wanted == strafe) {
            // A model without this animation just stands.
            if (strafe != "" && now - strafeAt > NpcbGuardAi.startMillis && getPlayerAni(npc_id) != strafe) {
                side = 0;
            }

            return;
        }

        strafe = wanted;
        strafeAt = now;
        if (wanted == "") {
            stand(npc_id);
        } else {
            playAni(npc_id, wanted);
        }
    }

    function choosePath(position) {
        if (side == 0) {
            return;
        }

        local radians = heading * PI / 180.0;
        if (npcbStepIsSafe(position, cos(radians) * side, -sin(radians) * side, NpcbGuardAi.probe)) {
            return;
        }

        side = turnedBack ? 0 : -side;
        turnedBack = true;
    }

    function stand(npc_id) {
        if (isPlayerCreated(npc_id)) {
            playAni(npc_id, "S_" + prefixOf(npc_id) + "RUN");
        }
    }

    function finish(npc_id, value) {
        result = value;
        rest(npc_id);
        return true;
    }

    function rest(npc_id) {
        if (strafe != "" || dodge != "") {
            strafe = "";
            dodge = "";
            stand(npc_id);
        }
    }

    function onDeinit(npc_id) {
        rest(npc_id);
    }
}
