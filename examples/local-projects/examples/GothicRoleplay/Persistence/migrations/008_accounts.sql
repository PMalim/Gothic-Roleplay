CREATE TABLE account (
    id             bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    login          text        NOT NULL,
    password_hash  text        NOT NULL,
    recovery_hash  text        NOT NULL,
    created_at     timestamptz NOT NULL DEFAULT now(),
    last_login_at  timestamptz NOT NULL DEFAULT now()
);

CREATE UNIQUE INDEX account_login ON account (lower(login));

ALTER TABLE player
    ADD COLUMN account_id     bigint REFERENCES account (id),
    ADD COLUMN is_female      boolean,
    ADD COLUMN skin           smallint,
    ADD COLUMN head           text,
    ADD COLUMN face           smallint,
    ADD COLUMN height         smallint,
    ADD COLUMN build          smallint,
    ADD COLUMN has_inventory  boolean NOT NULL DEFAULT false;

CREATE INDEX player_account ON player (account_id);

-- Characters from before the accounts may share a name until somebody claims them.
CREATE UNIQUE INDEX player_name ON player (lower(nickname COLLATE "und-x-icu")) WHERE account_id IS NOT NULL;

CREATE TABLE player_item (
    player_id  bigint  NOT NULL REFERENCES player (id) ON DELETE CASCADE,
    item       text    NOT NULL,
    amount     integer NOT NULL CHECK (amount > 0),
    PRIMARY KEY (player_id, item)
);

CREATE TABLE player_gear (
    player_id  bigint NOT NULL REFERENCES player (id) ON DELETE CASCADE,
    slot       text   NOT NULL,
    item       text   NOT NULL,
    PRIMARY KEY (player_id, slot)
);
