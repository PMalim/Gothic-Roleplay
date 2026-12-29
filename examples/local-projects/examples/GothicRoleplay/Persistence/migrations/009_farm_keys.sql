-- Vino, Maleth and Hilda used to be generated workers. Now they are ordinary residents, so everything known about them moves to their own keys.
CREATE TEMP TABLE moved_npc (old_key text PRIMARY KEY, new_key text NOT NULL) ON COMMIT DROP;

INSERT INTO moved_npc VALUES
    ('raker:vino', 'bau_952_vino'),
    ('sweeper:maleth', 'bau_954_maleth'),
    ('cook:hilda', 'bau_951_hilda');

INSERT INTO npc (key, name, label, community)
SELECT moved_npc.new_key, npc.name, npc.label, npc.community
FROM npc JOIN moved_npc ON moved_npc.old_key = npc.key
ON CONFLICT (key) DO NOTHING;

INSERT INTO player_npc_relation (player_id, npc_key, affinity, talks, hits, kills, last_talk_at)
SELECT relation.player_id, moved_npc.new_key, relation.affinity, relation.talks, relation.hits, relation.kills, relation.last_talk_at
FROM player_npc_relation AS relation JOIN moved_npc ON moved_npc.old_key = relation.npc_key
ON CONFLICT (player_id, npc_key) DO NOTHING;

DELETE FROM player_npc_relation USING moved_npc WHERE npc_key = old_key;
DELETE FROM npc USING moved_npc WHERE key = old_key;

INSERT INTO npc_death (npc_key, name, community, killed_by, killed_at)
SELECT moved_npc.new_key, death.name, death.community, death.killed_by, death.killed_at
FROM npc_death AS death JOIN moved_npc ON moved_npc.old_key = death.npc_key
ON CONFLICT (npc_key) DO NOTHING;

DELETE FROM npc_death USING moved_npc WHERE npc_key = old_key;

INSERT INTO player_memory (player_id, fact, value, changed_at)
SELECT memory.player_id, replace(memory.fact, old_key, new_key), memory.value, memory.changed_at
FROM player_memory AS memory JOIN moved_npc ON position(old_key IN memory.fact) > 0
ON CONFLICT (player_id, fact) DO NOTHING;

DELETE FROM player_memory USING moved_npc WHERE position(old_key IN fact) > 0;
