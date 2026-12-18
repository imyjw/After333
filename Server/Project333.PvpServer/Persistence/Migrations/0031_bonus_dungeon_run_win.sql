begin;

-- 2026-12-12 (CC-20261212-06): the Gold Dungeon becomes the Bonus Dungeon.
-- One admission per paid run (enforced by AiChallengeService.RunLimit under the wallet lock).
-- A win grants Resource Gold 10 and also one win on the bound run in the same transaction;
-- run_win_awarded records whether that run win was applied (false when the run had already ended).
-- Existing attempts, refunds, receipts and rewards are not rewritten; no run wins are back-filled.
alter table ai_challenge_attempts
    add column if not exists run_win_awarded boolean not null default false;
alter table ai_challenge_attempts
    drop constraint if exists ai_challenge_run_win_check;
alter table ai_challenge_attempts
    add constraint ai_challenge_run_win_check
    check (not run_win_awarded or (status = 'completed' and won is true));

insert into schema_migrations(version) values ('0031_bonus_dungeon_run_win')
on conflict(version) do nothing;
commit;
