begin;

-- 2026-12-12 (CC-20261212-07): Stardust (별의 조각) upgrade material.
-- Card upgrades now need card copies + account gold + Stardust. Target level costs (user-confirmed):
--   Lv.1: copies 3,  gold 10,  Stardust 3
--   Lv.2: copies 13, gold 100, Stardust 33
--   Lv.3: copies 33, gold 333, Stardust 333
-- Previously copies and gold were both 3/33/333. Existing upgrade levels, copies and balances stay;
-- nothing spent under the old costs is refunded. Every wallet starts with 0 Stardust (no starting grant).
alter table user_wallets
    add column if not exists stardust bigint not null default 0;
alter table user_wallets
    drop constraint if exists user_wallets_stardust_nonnegative;
alter table user_wallets
    add constraint user_wallets_stardust_nonnegative check (stardust >= 0);

alter table account_transactions
    add column if not exists stardust_delta bigint not null default 0;

alter table reward_grants
    add column if not exists stardust_delta bigint not null default 0;

alter table card_upgrade_costs
    add column if not exists required_stardust bigint not null default 0;
alter table card_upgrade_costs
    drop constraint if exists card_upgrade_costs_required_stardust_nonnegative;
alter table card_upgrade_costs
    add constraint card_upgrade_costs_required_stardust_nonnegative check (required_stardust >= 0);

insert into card_upgrade_costs (level_from, level_to, required_copy_count, required_resource_gold, required_stardust)
values
    (0, 1, 3, 10, 3),
    (1, 2, 13, 100, 33),
    (2, 3, 33, 333, 333)
on conflict (level_from, level_to)
do update set
    required_copy_count = excluded.required_copy_count,
    required_resource_gold = excluded.required_resource_gold,
    required_stardust = excluded.required_stardust;

-- Shop Stardust purchases use the same idempotent operation receipts as ticket and card-pack purchases.
alter table account_operation_receipts
    drop constraint if exists account_operation_receipts_operation_type_check;
alter table account_operation_receipts
    add constraint account_operation_receipts_operation_type_check
    check (operation_type in ('ticket_purchase', 'card_upgrade', 'card_pack_purchase', 'stardust_purchase'));

-- Administrator gifts may also carry Stardust.
alter table gift_campaigns
    add column if not exists stardust bigint not null default 0;
alter table gift_campaigns
    drop constraint if exists gift_campaigns_items_check;
alter table gift_campaigns
    add constraint gift_campaigns_items_check check (
        tickets >= 0 and resource_gold >= 0 and stardust >= 0
        and (tickets > 0 or resource_gold > 0 or stardust > 0));

insert into schema_migrations(version) values ('0032_stardust')
on conflict(version) do nothing;
commit;
