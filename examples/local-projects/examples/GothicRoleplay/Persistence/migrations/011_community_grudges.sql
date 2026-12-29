-- Fights and grudges belong to a whole community now, not to one of its factions, and Lobart's people are no longer called just "farm".
CREATE TEMP TABLE moved_faction (old_name text PRIMARY KEY, new_name text NOT NULL) ON COMMIT DROP;

INSERT INTO moved_faction VALUES
    ('farm', 'lobart'),
    ('villagers', 'khorinis'),
    ('guards', 'khorinis'),
    ('paladins', 'khorinis'),
    ('mercenaries', 'onar');

INSERT INTO player_grudge (player_id, faction, hours_left)
SELECT player_id, new_name, max(hours_left)
FROM player_grudge JOIN moved_faction ON old_name = faction
GROUP BY player_id, new_name
ON CONFLICT (player_id, faction) DO UPDATE SET hours_left = greatest(player_grudge.hours_left, excluded.hours_left);

DELETE FROM player_grudge USING moved_faction WHERE faction = old_name;

ALTER TABLE player_grudge RENAME COLUMN faction TO community;
