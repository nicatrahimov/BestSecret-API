#!/bin/sh
set -eu

# BusyBox cron uses the container time zone (UTC).
printf '%s\n' '0 2 * * * /bin/sh /scripts/backup.sh >> /proc/1/fd/1 2>&1' > /etc/crontabs/root
exec crond -f -c /etc/crontabs -l 8 -L /dev/stdout
