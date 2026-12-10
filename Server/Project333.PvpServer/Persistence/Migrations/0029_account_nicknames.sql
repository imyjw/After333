begin;

-- 2026-12-10 (CC-20261210-01): every account must choose a nickname before playing.
-- Nicknames may repeat; a permanent public player code (8 characters, no 0/O/1/I/L)
-- tells accounts apart for support and gifts. accounts.display_name holds the nickname.
--   nickname_set_at     null = the account must (re)choose a nickname (new, existing, or reset by an operator)
--   nickname_changed_at last time the player chose a nickname (30-day change cooldown)
alter table accounts add column if not exists nickname_set_at timestamptz null;
alter table accounts add column if not exists nickname_changed_at timestamptz null;
alter table accounts add column if not exists player_code text null;

create or replace function project333_new_player_code()
returns text
language plpgsql
volatile
as $$
declare
    alphabet constant text := 'ABCDEFGHJKMNPQRSTUVWXYZ23456789';
    candidate text;
    attempt integer := 0;
begin
    loop
        candidate := '';
        for i in 1..8 loop
            candidate := candidate || substr(alphabet, 1 + floor(random() * length(alphabet))::integer, 1);
        end loop;
        exit when not exists (select 1 from accounts where player_code = candidate);
        attempt := attempt + 1;
        if attempt > 32 then
            raise exception 'Could not allocate a unique player code.';
        end if;
    end loop;
    return candidate;
end;
$$;

do $$
declare
    account_row record;
begin
    for account_row in select id from accounts where player_code is null order by created_at, id loop
        update accounts set player_code = project333_new_player_code() where id = account_row.id;
    end loop;
end;
$$;

alter table accounts alter column player_code set default project333_new_player_code();
alter table accounts alter column player_code set not null;
create unique index if not exists accounts_player_code_key on accounts(player_code);

-- Until now Google sign-in copied the Google profile name (often a real name) into display_name.
-- Existing accounts have not chosen a nickname, so replace that name with the placeholder;
-- they are asked for a nickname on their next visit. Deleted accounts keep '탈퇴한 사용자'.
update accounts
   set display_name = '모험가',
       updated_at = now()
 where nickname_set_at is null
   and account_status <> 'deleted';

insert into schema_migrations (version)
values ('0029_account_nicknames')
on conflict (version) do nothing;

commit;
