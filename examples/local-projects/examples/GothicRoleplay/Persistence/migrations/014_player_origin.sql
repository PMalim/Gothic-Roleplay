-- Where a character comes from and who they were. Null: a new character, who still has to say it in the prologue.
ALTER TABLE player ADD COLUMN home text, ADD COLUMN calling text;
UPDATE player SET home = '' WHERE has_inventory OR play_seconds > 0;
