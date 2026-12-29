-- Houses and stalls of players. Their things and the earned gold lie in chest_item. Players are known by their identity key.
CREATE TABLE lease (
    place      text         PRIMARY KEY,
    owner_key  text         NOT NULL,
    owner      text         NOT NULL,
    until      timestamptz  NOT NULL
);

CREATE TABLE good_price (
    owner_key  text     NOT NULL,
    item       text     NOT NULL,
    price      integer  NOT NULL CHECK (price > 0),
    PRIMARY KEY (owner_key, item)
);
