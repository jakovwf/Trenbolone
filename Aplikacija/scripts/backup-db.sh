#!/usr/bin/env bash
# Dnevni dump lokalne baze i probni povratak u privremenu bazu.
set -euo pipefail
umask 077

DB_CONTAINER=trenbolone_db
DIR="$HOME/backups/trenbolone-db"
KEEP_DAYS=14
CHECK_DB=trenbolone_restore_check

mkdir -p "$DIR"
exec 9>"$DIR/.lock"
flock -n 9 || { echo "Backup vec traje"; exit 1; }

FILE="$DIR/trenbolone-$(date +%Y%m%d-%H%M%S).dump"
TMP="$FILE.partial"

in_db() { docker exec -i "$DB_CONTAINER" sh -c "$1"; }
drop_check() { in_db "dropdb -U \"\$POSTGRES_USER\" --if-exists $CHECK_DB" 2>/dev/null; }
trap 'rm -f "$TMP"; drop_check || true' EXIT

in_db 'pg_dump -U "$POSTGRES_USER" -d "$POSTGRES_DB" -Fc --no-owner --no-acl' > "$TMP"

drop_check
in_db "createdb -U \"\$POSTGRES_USER\" -T template0 $CHECK_DB"
in_db "pg_restore -U \"\$POSTGRES_USER\" -d $CHECK_DB --exit-on-error --single-transaction --no-owner --no-acl" < "$TMP"

TABLES="select count(*) from pg_tables where schemaname='public'"
live=$(in_db "psql -XAtq -U \"\$POSTGRES_USER\" -d \"\$POSTGRES_DB\"" <<< "$TABLES")
restored=$(in_db "psql -XAtq -U \"\$POSTGRES_USER\" -d $CHECK_DB" <<< "$TABLES")
users=$(in_db "psql -XAtq -U \"\$POSTGRES_USER\" -d $CHECK_DB" <<< 'select count(*) from "Users"')
if [ "$live" != "$restored" ] || [ "$users" -lt 1 ]; then
  echo "$(date -Is) GRESKA: probni povratak nije ispravan (tabele $restored/$live, korisnici $users)"
  exit 1
fi

mv "$TMP" "$FILE"
find "$DIR" -maxdepth 1 -name 'trenbolone-*.dump' -mtime +"$KEEP_DAYS" -delete
echo "$(date -Is) OK: $(basename "$FILE"), tabele $restored, korisnici $users"
