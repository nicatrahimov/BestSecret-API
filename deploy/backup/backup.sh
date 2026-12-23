#!/bin/sh
set -eu
umask 077

timestamp=$(date -u '+%Y%m%dT%H%M%SZ')
BACKUP_STAGE=$(mktemp -d /backups/.pending.XXXXXXXX)
export BACKUP_STAGE
trap 'rm -rf -- "$BACKUP_STAGE"' EXIT
trap 'exit 1' HUP INT TERM

# Image writers insert/update/delete references in these tables before removing
# old files. Hold write-conflicting locks while capturing both halves.
# Keep the advisory lock key aligned with BestSecretTransaction.LockCatalogAsync.
psql -Xq -v ON_ERROR_STOP=1 <<'SQL'
BEGIN;
SET LOCAL lock_timeout = '30s';
SELECT pg_advisory_xact_lock(728201, 1);
LOCK TABLE categories, audiences, products, product_images, banners IN SHARE MODE;
\! pg_dump --format=custom --no-owner --no-privileges --lock-wait-timeout=30s --file="$BACKUP_STAGE/database.dump" && tar -cf "$BACKUP_STAGE/images.tar" -C /images . && touch "$BACKUP_STAGE/.captured"
COMMIT;
SQL

test -f "$BACKUP_STAGE/.captured"
rm -- "$BACKUP_STAGE/.captured"
(
  cd "$BACKUP_STAGE"
  sha256sum database.dump images.tar > SHA256SUMS
)
destination="/backups/bestsecret-$timestamp-${BACKUP_STAGE##*.}"
mv -- "$BACKUP_STAGE" "$destination"
printf 'Backup ready: %s\n' "$destination"

find /backups -mindepth 1 -maxdepth 1 -type d -name 'bestsecret-20??????T??????Z-*' -mtime +13 -exec rm -rf -- {} +
