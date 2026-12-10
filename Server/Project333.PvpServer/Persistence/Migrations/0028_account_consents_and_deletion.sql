begin;

-- 2026-12-09 (CC-20261209-02): the login gate asks for the terms of service, the privacy policy
-- and an "aged 14 or over" confirmation. Every agreement is stored as a row (history kept) so the
-- server can show which document versions an account accepted and when.
create table account_consents (
    id uuid primary key default gen_random_uuid(),
    account_id uuid not null references accounts(id) on delete cascade,
    terms_version text not null,
    privacy_version text not null,
    age_confirmed boolean not null,
    source text not null,
    client_version text null,
    agreed_at timestamptz not null default now(),
    constraint account_consents_source_check check (source in ('google_login', 'consent_prompt')),
    constraint account_consents_age_check check (age_confirmed)
);

create index account_consents_account_idx
    on account_consents(account_id, agreed_at desc);

-- Account deletion (Google Play requirement, user decision: delete at once after confirmation).
-- The row stays as an anonymous "deleted" account so economy/battle history keeps its references;
-- personal data (sign-in identities, sessions with IP/user agent, display name) is removed.
alter table accounts add column if not exists deleted_at timestamptz null;

insert into schema_migrations (version)
values ('0028_account_consents_and_deletion')
on conflict (version) do nothing;

commit;
