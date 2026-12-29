CREATE TABLE player_attribute (
    player_id  bigint  NOT NULL REFERENCES player (id) ON DELETE CASCADE,
    attribute  text    NOT NULL,
    raised     integer NOT NULL,
    PRIMARY KEY (player_id, attribute)
);
