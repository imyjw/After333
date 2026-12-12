begin;

-- 2026-12-12 (CC-20261212-01): deck-building offer reroll.
-- A drafting run may replace its current three-card offer with a new random offer
-- (free, the Legendary opening offer included). The limit (3 per run) is enforced by the
-- server code under the draft_runs row lock; the database only rejects negative counts.
--   draft_runs.draft_rerolls_used  committed rerolls of this run
--   draft_run_rerolls              each discarded/new offer and the client's request id, so a
--                                  resent request is answered without rerolling again
alter table draft_runs
    add column if not exists draft_rerolls_used integer not null default 0;
alter table draft_runs
    drop constraint if exists draft_runs_draft_rerolls_used_nonnegative;
alter table draft_runs
    add constraint draft_runs_draft_rerolls_used_nonnegative
    check (draft_rerolls_used >= 0);

create table if not exists draft_run_rerolls (
    run_id uuid not null references draft_runs(id) on delete cascade,
    reroll_index integer not null,
    pick_index integer not null,
    request_id uuid not null,
    discarded_offer_card_ids jsonb not null,
    new_offer_card_ids jsonb not null,
    rerolled_at timestamptz not null default now(),
    primary key (run_id, reroll_index),
    constraint draft_run_rerolls_reroll_index_nonnegative check (reroll_index >= 0),
    constraint draft_run_rerolls_pick_index_range check (pick_index >= 0 and pick_index < 33)
);

create unique index if not exists draft_run_rerolls_request_id_key
    on draft_run_rerolls(run_id, request_id);

insert into schema_migrations(version) values ('0030_draft_offer_rerolls')
on conflict(version) do nothing;
commit;
