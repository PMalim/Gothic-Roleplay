-- World content: one row is one mission, recipe, item, guild, character or tree.
-- The type json (not jsonb), because the order of fields matters, e.g. in conversations.
CREATE TABLE content_entry (
    path        text        NOT NULL,
    section     text        NOT NULL,
    id          text        NOT NULL,
    shape       text        NOT NULL CHECK (shape IN ('value', 'map', 'list', 'file')),
    position    integer     NOT NULL,
    body        json        NOT NULL,
    updated_at  timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (path, section, id)
);

-- What came last from the behaviors/ files. The difference between this and content_entry are changes of the administrator.
CREATE TABLE content_seed (
    path     text NOT NULL,
    section  text NOT NULL,
    id       text NOT NULL,
    hash     text NOT NULL,
    PRIMARY KEY (path, section, id)
);
