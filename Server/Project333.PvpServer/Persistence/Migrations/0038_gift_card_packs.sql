begin;

-- 2026-12-14 (AG-20261213-02 follow-up): Administrator gifts may attach unopened card packs
-- (general_5 and rarity_{common,uncommon,rare,unique,legendary}_5) credited to user_pack_inventory on claim.
alter table gift_campaigns
    add column if not exists pack_rewards jsonb not null default '[]'::jsonb;

alter table gift_campaigns
    drop constraint if exists gift_campaigns_pack_rewards_array_check;
alter table gift_campaigns
    add constraint gift_campaigns_pack_rewards_array_check
    check (jsonb_typeof(pack_rewards) = 'array');

alter table gift_campaigns
    drop constraint if exists gift_campaigns_items_check;
alter table gift_campaigns
    add constraint gift_campaigns_items_check check (
        tickets >= 0 and resource_gold >= 0 and stardust >= 0
        and (
            tickets > 0
            or resource_gold > 0
            or stardust > 0
            or jsonb_array_length(pack_rewards) > 0
        ));

insert into schema_migrations(version) values ('0038_gift_card_packs')
on conflict (version) do nothing;
commit;
