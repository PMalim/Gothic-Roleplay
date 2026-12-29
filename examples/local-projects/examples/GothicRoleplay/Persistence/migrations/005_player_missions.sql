CREATE TABLE player_mission (
    player_id  bigint  NOT NULL REFERENCES player (id) ON DELETE CASCADE,
    mission    text    NOT NULL,
    is_done    boolean NOT NULL,
    PRIMARY KEY (player_id, mission)
);
