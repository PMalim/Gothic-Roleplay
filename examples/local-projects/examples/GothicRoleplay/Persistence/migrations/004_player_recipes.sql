CREATE TABLE player_recipe (
    player_id  bigint NOT NULL REFERENCES player (id) ON DELETE CASCADE,
    recipe     text   NOT NULL,
    PRIMARY KEY (player_id, recipe)
);
