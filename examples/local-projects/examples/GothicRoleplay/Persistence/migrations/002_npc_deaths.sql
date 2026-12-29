CREATE TABLE npc_death (
    npc_key    text PRIMARY KEY,
    name       text        NOT NULL,
    community  text        NOT NULL,
    killed_by  text        NOT NULL,
    killed_at  timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE player_vendetta (
    player_id  bigint NOT NULL REFERENCES player (id) ON DELETE CASCADE,
    community  text   NOT NULL,
    PRIMARY KEY (player_id, community)
);
