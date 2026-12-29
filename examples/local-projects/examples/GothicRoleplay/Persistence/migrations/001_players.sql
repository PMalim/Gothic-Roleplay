CREATE TABLE player (
    id            bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    identity_key  text        NOT NULL UNIQUE,
    nickname      text        NOT NULL,
    guild         text        NOT NULL,
    world         text        NOT NULL,
    x             real        NOT NULL,
    y             real        NOT NULL,
    z             real        NOT NULL,
    angle         real        NOT NULL,
    health        integer     NOT NULL,
    play_seconds  bigint      NOT NULL DEFAULT 0,
    created_at    timestamptz NOT NULL DEFAULT now(),
    last_seen_at  timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE player_person (
    player_id   bigint NOT NULL REFERENCES player (id) ON DELETE CASCADE,
    person_key  text   NOT NULL,
    name        text   NOT NULL,
    relation    text   NOT NULL,
    note        text   NOT NULL,
    PRIMARY KEY (player_id, person_key)
);

CREATE TABLE npc (
    key        text PRIMARY KEY,
    name       text NOT NULL,
    label      text NOT NULL,
    community  text NOT NULL
);

CREATE INDEX npc_community ON npc (community);

CREATE TABLE player_npc_relation (
    player_id     bigint      NOT NULL REFERENCES player (id) ON DELETE CASCADE,
    npc_key       text        NOT NULL REFERENCES npc (key),
    affinity      smallint    NOT NULL CHECK (affinity BETWEEN -100 AND 100),
    talks         integer     NOT NULL,
    hits          integer     NOT NULL,
    kills         integer     NOT NULL,
    last_talk_at  timestamptz,
    PRIMARY KEY (player_id, npc_key)
);

CREATE INDEX player_npc_relation_npc ON player_npc_relation (npc_key);

CREATE TABLE player_community_relation (
    player_id   bigint   NOT NULL REFERENCES player (id) ON DELETE CASCADE,
    community   text     NOT NULL,
    reputation  smallint NOT NULL CHECK (reputation BETWEEN -100 AND 100),
    PRIMARY KEY (player_id, community)
);

CREATE TABLE player_grudge (
    player_id   bigint           NOT NULL REFERENCES player (id) ON DELETE CASCADE,
    faction     text             NOT NULL,
    hours_left  double precision NOT NULL,
    PRIMARY KEY (player_id, faction)
);
