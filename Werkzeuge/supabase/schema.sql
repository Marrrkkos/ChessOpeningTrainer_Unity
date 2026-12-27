-- Repertoire Forge: Datenbank für Anmeldung und Abgleich.
-- In Supabase unter "SQL Editor" einfügen und ausführen. Kann gefahrlos noch einmal ausgeführt werden.
--
-- Grenzen pro Nutzer (stehen hier, damit sie auch gelten, wenn jemand die App umgeht):
--   200 Eröffnungen, 0,2 MB pro Eröffnung, 1 MB zusammen, 0,1 MB Trainingswerte

create table if not exists public.openings (
    user_id uuid    not null default auth.uid() references auth.users (id) on delete cascade,
    id      uuid    not null,
    name    text    not null check (char_length(name) <= 200),
    white   boolean not null default true,
    pgn     text    not null default '' check (octet_length(pgn) <= 200000),
    deleted boolean not null default false,   -- Merker, damit andere Geräte die Eröffnung auch löschen
    version bigint  not null default 1,       -- zählt der Server bei jeder Änderung hoch
    primary key (user_id, id)
);

create table if not exists public.profiles (
    user_id uuid not null default auth.uid() primary key references auth.users (id) on delete cascade,
    stats   text not null default '' check (octet_length(stats) <= 100000)
);

-- Jeder sieht und ändert nur seine eigenen Zeilen
alter table public.openings enable row level security;
alter table public.profiles enable row level security;

revoke all on public.openings, public.profiles from anon, authenticated;
grant select, insert, update on public.openings, public.profiles to authenticated;

drop policy if exists "own openings" on public.openings;
create policy "own openings" on public.openings for all to authenticated
    using ((select auth.uid()) = user_id) with check ((select auth.uid()) = user_id);

drop policy if exists "own profile" on public.profiles;
create policy "own profile" on public.profiles for all to authenticated
    using ((select auth.uid()) = user_id) with check ((select auth.uid()) = user_id);

-- Version hochzählen und Grenzen prüfen
create or replace function public.check_opening() returns trigger
language plpgsql security definer set search_path = '' as $$
declare
    all_rows integer;
    active   integer;
    bytes    bigint;
begin
    -- zwei gleichzeitige Anfragen desselben Nutzers nacheinander prüfen
    perform pg_advisory_xact_lock(hashtextextended(new.user_id::text, 0));

    if tg_op = 'UPDATE' then new.version := old.version + 1; else new.version := 1; end if;
    if new.deleted then new.pgn := ''; end if;

    select count(*), count(*) filter (where not deleted), coalesce(sum(octet_length(pgn)), 0)
      into all_rows, active, bytes
      from public.openings where user_id = new.user_id and id <> new.id;

    if not new.deleted and active >= 200 then raise exception 'limit_openings'; end if;
    if not new.deleted and bytes + octet_length(new.pgn) > 1000000 then raise exception 'limit_storage'; end if;
    if tg_op = 'INSERT' and all_rows >= 2000 then raise exception 'limit_openings'; end if;
    return new;
end $$;
revoke all on function public.check_opening() from public, anon, authenticated;

drop trigger if exists check_opening on public.openings;
create trigger check_opening before insert or update on public.openings
    for each row execute function public.check_opening();

-- Konto löschen: entfernt den Nutzer, seine Eröffnungen und Werte gehen automatisch mit
create or replace function public.delete_account() returns void
language sql security definer set search_path = '' as $$
    delete from auth.users where id = auth.uid();
$$;
revoke all on function public.delete_account() from public, anon;
grant execute on function public.delete_account() to authenticated;
