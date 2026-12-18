begin;

-- 2026-12-13 (AG-20261213-02): Unopened card-pack inventory & dedicated pack opening flow.
-- Shop card packs, Run-end packs (general + rarity), and Daily Dungeon card packs are credited
-- into user_pack_inventory and drawn only when opened in the Card Pack Opening scene.
-- Existing immediate-draw receipts (CardPack5/CardPack10, reward_grants.opened_packs,
-- ai_challenge_attempts.pack_card_ids) remain untouched and replayable.

alter table account_operation_receipts
    drop constraint if exists account_operation_receipts_operation_type_check;
alter table account_operation_receipts
    add constraint account_operation_receipts_operation_type_check
    check (operation_type in (
        'ticket_purchase',
        'card_upgrade',
        'card_pack_purchase',
        'stardust_purchase',
        'card_copy_purchase',
        'pack_open'));

alter table pack_openings
    add column if not exists request_id uuid null;
alter table pack_openings
    add column if not exists opened_count integer not null default 1;
alter table pack_openings
    add column if not exists surplus_gold_delta bigint not null default 0;
alter table pack_openings
    add column if not exists surplus_conversions jsonb not null default '[]'::jsonb;
alter table pack_openings
    drop constraint if exists pack_openings_opened_count_positive;
alter table pack_openings
    add constraint pack_openings_opened_count_positive check (opened_count > 0);
alter table pack_openings
    drop constraint if exists pack_openings_surplus_gold_nonnegative;
alter table pack_openings
    add constraint pack_openings_surplus_gold_nonnegative check (surplus_gold_delta >= 0);
create unique index if not exists pack_openings_account_request_unique_idx
    on pack_openings(account_id, request_id)
    where request_id is not null;

alter table ai_challenge_attempts
    add column if not exists pack_id_awarded text null;
alter table ai_challenge_attempts
    drop constraint if exists ai_challenge_result_check;
alter table ai_challenge_attempts
    add constraint ai_challenge_result_check check (
        (status = 'completed' and result_id is not null and won is not null)
        or (status <> 'completed' and result_id is null and won is null and resource_gold_awarded = 0
            and tickets_awarded = 0 and stardust_awarded = 0 and pack_card_ids is null and pack_id_awarded is null));

insert into schema_migrations(version) values ('0037_card_pack_inventory_opening')
on conflict(version) do nothing;
commit;
