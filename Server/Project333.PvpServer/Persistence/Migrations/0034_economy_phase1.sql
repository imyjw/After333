begin;

-- 2026-12-13 (CC-20261213-02): economy phase 1, docs/economy_design.md §3, §9, §14.
-- Upgrade costs per target level (user-confirmed):
--   Lv.1: copies 3,  gold 10,  Stardust 1
--   Lv.2: copies 10, gold 100, Stardust 5
--   Lv.3: copies 30, gold 333, Stardust 20
-- Existing upgrade levels, copies and balances stay; nothing spent under earlier costs is refunded.
insert into card_upgrade_costs (level_from, level_to, required_copy_count, required_resource_gold, required_stardust)
values
    (0, 1, 3, 10, 1),
    (1, 2, 10, 100, 5),
    (2, 3, 30, 333, 20)
on conflict (level_from, level_to)
do update set
    required_copy_count = excluded.required_copy_count,
    required_resource_gold = excluded.required_resource_gold,
    required_stardust = excluded.required_stardust;

-- 신규 마스터 기프트: one campaign row; every new account gets one gift_inbox row at sign-up.
-- The existing target rule allowed only "all existing accounts" or an explicit account list.
alter table gift_campaigns
    add column if not exists auto_new_account boolean not null default false;
alter table gift_campaigns
    drop constraint if exists gift_campaigns_targets_check;
alter table gift_campaigns
    add constraint gift_campaigns_targets_check check (
        (auto_new_account and not all_existing_accounts and cardinality(target_account_ids) = 0)
        or (not auto_new_account and all_existing_accounts and cardinality(target_account_ids) = 0)
        or (not auto_new_account and not all_existing_accounts and cardinality(target_account_ids) > 0));

insert into gift_campaigns(
    id, request_hash, title, message, tickets, resource_gold, stardust,
    all_existing_accounts, target_account_ids, admin_reason, auto_new_account, expires_at)
values (
    'a3330000-0000-4000-8000-000000000001',
    'ba116d4034068ffddef2d173fe9df0d5aad79d086c33ee51a1519ba3810f6137',
    '신규 마스터 기프트',
    '',
    3,
    333,
    3,
    false,
    '{}'::uuid[],
    'New account welcome gift (CC-20261213-02)',
    true,
    null)
on conflict (id) do nothing;

-- Sunday Daily Dungeon pays 1 ticket per win (was 3). Rows written under the earlier amount stay valid.
alter table ai_challenge_attempts drop constraint if exists ai_challenge_daily_reward_amounts_check;
alter table ai_challenge_attempts add constraint ai_challenge_daily_reward_amounts_check
    check (tickets_awarded in (0, 1, 3) and stardust_awarded in (0, 1));

insert into schema_migrations(version) values ('0034_economy_phase1')
on conflict(version) do nothing;
commit;
