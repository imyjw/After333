begin;

-- 2026-12-12 (CC-20261212-08): Daily Dungeon (요일 던전). Rules: docs/daily_dungeon.md.
-- One deck-building per account per Korean calendar day, separate from the paid run (draft_runs keeps its
-- one-active-run rule and every "current run" query untouched). Three admissions per Korean day.
-- Admissions reuse ai_challenge_attempts (challenge_kind 'daily') so join, reconnect, startup cancellation
-- and result settlement stay one flow. Existing Bonus Dungeon rows become challenge_kind 'bonus'.

create table if not exists daily_dungeon_drafts (
    id uuid primary key,
    account_id uuid not null references accounts(id) on delete cascade,
    dungeon_day date not null,
    status text not null,
    draft_seed integer not null,
    picks jsonb not null default '[]'::jsonb,
    current_offer_card_ids jsonb not null default '[]'::jsonb,
    rerolls_used integer not null default 0,
    deck_id uuid null references decks(id),
    created_at timestamptz not null default clock_timestamp(),
    updated_at timestamptz not null default clock_timestamp(),
    completed_at timestamptz null,
    constraint daily_dungeon_drafts_status_check check (status in ('drafting', 'ready')),
    constraint daily_dungeon_drafts_rerolls_check check (rerolls_used >= 0),
    constraint daily_dungeon_drafts_ready_check check ((status = 'ready') = (deck_id is not null)),
    constraint daily_dungeon_drafts_one_per_day unique (account_id, dungeon_day)
);

create table if not exists daily_dungeon_draft_rerolls (
    draft_id uuid not null references daily_dungeon_drafts(id) on delete cascade,
    reroll_index integer not null,
    pick_index integer not null,
    request_id uuid not null,
    discarded_offer_card_ids jsonb not null,
    new_offer_card_ids jsonb not null,
    rerolled_at timestamptz not null default clock_timestamp(),
    primary key (draft_id, reroll_index),
    constraint daily_dungeon_draft_rerolls_request_key unique (draft_id, request_id),
    constraint daily_dungeon_draft_rerolls_index_check check (reroll_index >= 0),
    constraint daily_dungeon_draft_rerolls_pick_check check (pick_index >= 0 and pick_index < 33)
);

alter table decks drop constraint if exists decks_deck_type_check;
alter table decks add constraint decks_deck_type_check
    check (deck_type in ('draft_run', 'pve', 'pvp', 'constructed', 'daily_dungeon'));

alter table ai_challenge_attempts
    add column if not exists challenge_kind text not null default 'bonus';
alter table ai_challenge_attempts
    alter column run_id drop not null;
alter table ai_challenge_attempts
    add column if not exists daily_draft_id uuid null references daily_dungeon_drafts(id);
alter table ai_challenge_attempts
    add column if not exists daily_reward_kind text null;
alter table ai_challenge_attempts
    add column if not exists tickets_awarded integer not null default 0;
alter table ai_challenge_attempts
    add column if not exists stardust_awarded bigint not null default 0;
alter table ai_challenge_attempts
    add column if not exists pack_card_ids jsonb null;

alter table ai_challenge_attempts drop constraint if exists ai_challenge_kind_check;
alter table ai_challenge_attempts add constraint ai_challenge_kind_check check (
    (challenge_kind = 'bonus' and run_id is not null and daily_draft_id is null and daily_reward_kind is null)
    or (challenge_kind = 'daily' and run_id is null and daily_draft_id is not null
        and daily_reward_kind in ('gold', 'card_pack', 'stardust', 'tickets')));

-- Bonus wins pay 10 gold; Daily gold wins pay 33.
alter table ai_challenge_attempts drop constraint if exists ai_challenge_attempts_resource_gold_awarded_check;
alter table ai_challenge_attempts add constraint ai_challenge_attempts_resource_gold_awarded_check
    check (resource_gold_awarded in (0, 10, 33));
alter table ai_challenge_attempts drop constraint if exists ai_challenge_daily_reward_amounts_check;
alter table ai_challenge_attempts add constraint ai_challenge_daily_reward_amounts_check
    check (tickets_awarded in (0, 3) and stardust_awarded in (0, 1));

alter table ai_challenge_attempts drop constraint if exists ai_challenge_result_check;
alter table ai_challenge_attempts add constraint ai_challenge_result_check check (
    (status = 'completed' and result_id is not null and won is not null)
    or (status <> 'completed' and result_id is null and won is null and resource_gold_awarded = 0
        and tickets_awarded = 0 and stardust_awarded = 0 and pack_card_ids is null));

create index if not exists ai_challenge_daily_kind_usage_idx
    on ai_challenge_attempts(account_id, challenge_day)
    where challenge_kind = 'daily' and refunded_at is null;

insert into schema_migrations(version) values ('0033_daily_dungeon')
on conflict(version) do nothing;
commit;
