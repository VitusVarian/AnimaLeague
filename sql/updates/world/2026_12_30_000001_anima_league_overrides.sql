-- Anima League world database overrides (applied at server startup).
-- Never edit after release; add a new dated SQL file for future changes.

-- 1. Double gold auto-loot pickup radius (stock default is 15 cells).
INSERT INTO system_settings (key, value)
VALUES ('gold_auto_loot_radius', 30)
ON CONFLICT(key) DO UPDATE SET value = excluded.value;

-- 2. Replace The Adorned completely with legacy 50%–150% roll range.
INSERT INTO mod_stat_overrides (mod_id, stat_index, minimum, maximum)
VALUES ('CorruptedMagicJewelModEffectUnique__1', 0, 50, 150)
ON CONFLICT(mod_id, stat_index) DO UPDATE SET
    minimum = excluded.minimum,
    maximum = excluded.maximum;

-- 3. Legacy 3.10 Shaper's Touch (5% Uber Elder drop) is rolled directly in AnimaDrops.BuildLegacyShapersTouch
--    so normal Shaper's Touch drops retain their 3.29 values. All 6 mods are 1-stat (stat_index = 0) in 3.29.3c.

