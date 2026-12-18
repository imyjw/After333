begin;

-- 2026-12-13 (AG-20261213-01): economy phase 3, docs/economy_design.md §8, §14.
-- Run-end reward grants store the opened card packs (pack kind and exact draw order) so a replayed
-- receipt shows the same pack-grouped reveal without re-rolling. Existing rows default to '[]'.
alter table reward_grants
    add column if not exists opened_packs jsonb not null default '[]'::jsonb;

insert into schema_migrations(version) values ('0036_economy_phase3')
on conflict(version) do nothing;
commit;
