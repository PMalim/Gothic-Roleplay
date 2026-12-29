CREATE TABLE player_memory (
    player_id   bigint      NOT NULL REFERENCES player (id) ON DELETE CASCADE,
    fact        text        NOT NULL,
    value       integer     NOT NULL,
    changed_at  timestamptz NOT NULL,
    PRIMARY KEY (player_id, fact)
);
