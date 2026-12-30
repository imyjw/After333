begin;

alter table accounts
    add column intro_status text not null default 'NotStarted'
        check (intro_status in ('NotStarted', 'InProgress', 'Completed', 'Skipped')),
    add column first_deck_guide_seen boolean not null default false;

insert into schema_migrations(version) values ('0039_account_onboarding')
on conflict (version) do nothing;
commit;
