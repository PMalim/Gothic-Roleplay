-- "Remember me": the game keeps a random token, the database only its SHA-256.
CREATE TABLE account_token (
    token_hash  text        PRIMARY KEY,
    account_id  bigint      NOT NULL REFERENCES account (id) ON DELETE CASCADE,
    used_at     timestamptz NOT NULL DEFAULT now()
);

CREATE INDEX account_token_account ON account_token (account_id);
