-- The diary of a character: what changed, by how much and why. The panel shows it and tells where items come from.
CREATE TABLE player_event (
    id         bigint       GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    player_id  bigint       NOT NULL REFERENCES player (id) ON DELETE CASCADE,
    at         timestamptz  NOT NULL,
    kind       text         NOT NULL,
    subject    text         NOT NULL,
    change     integer      NOT NULL,
    result     integer      NOT NULL,
    source     text         NOT NULL,
    detail     text         NOT NULL
);

CREATE INDEX player_event_of ON player_event (player_id, id DESC);
CREATE INDEX player_event_items ON player_event (player_id, subject) WHERE kind = 'item';
