-- Everyday life shared by players: chests, the notice board, letters and brotherhoods. Players are known by their identity
-- key, as in npc_death.
CREATE TABLE chest_item (
    chest   text     NOT NULL,
    item    text     NOT NULL,
    amount  integer  NOT NULL CHECK (amount > 0),
    PRIMARY KEY (chest, item)
);

CREATE TABLE notice (
    id          bigint       PRIMARY KEY,
    author_key  text         NOT NULL,
    author      text         NOT NULL,
    title       text         NOT NULL,
    body        text         NOT NULL,
    reward      integer      NOT NULL CHECK (reward >= 0),
    taker_key   text         NOT NULL DEFAULT '',
    taker       text         NOT NULL DEFAULT '',
    created_at  timestamptz  NOT NULL
);

CREATE TABLE letter (
    id        bigint       PRIMARY KEY,
    to_key    text         NOT NULL,
    sender    text         NOT NULL,
    body      text         NOT NULL,
    gold      integer      NOT NULL CHECK (gold >= 0),
    sent_at   timestamptz  NOT NULL
);

CREATE INDEX letter_to ON letter (to_key);

CREATE TABLE company (
    id    bigint  PRIMARY KEY,
    name  text    NOT NULL
);

CREATE TABLE company_member (
    player_key  text     PRIMARY KEY,
    company_id  bigint   NOT NULL REFERENCES company (id) ON DELETE CASCADE,
    name        text     NOT NULL,
    rank        text     NOT NULL
);

CREATE TABLE company_reputation (
    company_id  bigint            NOT NULL REFERENCES company (id) ON DELETE CASCADE,
    community   text              NOT NULL,
    reputation  double precision  NOT NULL,
    PRIMARY KEY (company_id, community)
);
