begin;

-- 2026-12-13 (CC-20261213-03): economy phase 2, docs/economy_design.md §5, §6.
-- Direct card copy purchase uses the same idempotent operation receipts as the other purchases.
alter table account_operation_receipts
    drop constraint if exists account_operation_receipts_operation_type_check;
alter table account_operation_receipts
    add constraint account_operation_receipts_operation_type_check
    check (operation_type in ('ticket_purchase', 'card_upgrade', 'card_pack_purchase', 'stardust_purchase', 'card_copy_purchase'));

-- Spare-copy gold conversion: one ledger row per converted card (card_count_delta 0, resource_gold_delta +N).
alter table account_transactions
    drop constraint if exists account_transactions_type_check;
alter table account_transactions
    add constraint account_transactions_type_check check (
        transaction_type in (
            'reward',
            'pack_open',
            'purchase',
            'craft',
            'upgrade',
            'ticket_spend',
            'admin_adjustment',
            'ad_reward',
            'surplus_conversion')
    );

-- Run-end receipts keep what became gold so a replay shows the same result.
alter table reward_grants
    add column if not exists surplus_gold_delta bigint not null default 0;
alter table reward_grants
    add column if not exists surplus_conversions jsonb not null default '[]'::jsonb;
alter table reward_grants
    drop constraint if exists reward_grants_surplus_gold_nonnegative;
alter table reward_grants
    add constraint reward_grants_surplus_gold_nonnegative check (surplus_gold_delta >= 0);

-- Daily Dungeon card-pack wins keep the same record.
alter table ai_challenge_attempts
    add column if not exists surplus_gold_awarded bigint not null default 0;
alter table ai_challenge_attempts
    add column if not exists surplus_conversions jsonb null;
alter table ai_challenge_attempts
    drop constraint if exists ai_challenge_surplus_gold_nonnegative;
alter table ai_challenge_attempts
    add constraint ai_challenge_surplus_gold_nonnegative check (surplus_gold_awarded >= 0);

insert into schema_migrations(version) values ('0035_economy_phase2')
on conflict(version) do nothing;
commit;
