begin;

-- User 2026-12-01: the card upgrade maximum level is 3 (previously 13).
-- Target Lv.1 / Lv.2 / Lv.3 cost 3 / 33 / 333 card copies and the same amount of account gold.
-- Wallets, ledgers and committed operation receipts remain; collection levels above 3 are reset below.
insert into card_upgrade_costs (
    level_from,
    level_to,
    required_copy_count,
    required_resource_gold
)
values
    (0, 1, 3, 3),
    (1, 2, 33, 33),
    (2, 3, 333, 333)
on conflict (level_from, level_to)
do update set
    required_copy_count = excluded.required_copy_count,
    required_resource_gold = excluded.required_resource_gold;

-- Lv.4-13 transitions no longer exist.
delete from card_upgrade_costs
where level_from >= 3;

-- User 2026-12-01 (pre-release, acquaintance accounts only): every collection card above the new maximum
-- (stored Lv.4-13) is reset to Lv.0 without refunding the copies or Resource Gold spent on it. Cards at
-- Lv.0-3 keep their level. Each reset writes one admin_adjustment ledger row with the previous level.
with reset_cards as (
    update user_card_collection as card
    set upgrade_level = 0,
        updated_at = now()
    from (
        select account_id, card_id, upgrade_level as previous_level
        from user_card_collection
        where upgrade_level > 3
    ) as previous
    where card.account_id = previous.account_id
      and card.card_id = previous.card_id
    returning card.account_id, card.card_id, previous.previous_level
)
insert into account_transactions (
    account_id,
    transaction_type,
    card_id,
    upgrade_level_before,
    upgrade_level_after,
    source_table
)
select
    account_id,
    'admin_adjustment',
    card_id,
    previous_level,
    0,
    'migration_0027_card_upgrade_max_level_three'
from reset_cards;

insert into schema_migrations (version)
values ('0027_card_upgrade_max_level_three')
on conflict (version) do nothing;

commit;
