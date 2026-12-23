# Production deployment

Run these commands from `deploy/` on the Linux host. Use a DNS hostname you control and point it at the host before starting Caddy. The public ports are 80/TCP and 443/TCP. Port 443/UDP serves HTTP/3. The API, SSR server and database use private Compose networks.

```sh
cp .env.example .env
chmod 600 .env
```

Set `DOMAIN`, `SITE__BASEURL`, `POSTGRES_PASSWORD`, `JWT__SIGNINGKEY`, `ADMIN__USERNAME` and `ADMIN__PASSWORD` in `.env`. Use a random hex value for the PostgreSQL password. A JWT key from `openssl rand -hex 32` meets the API's minimum length. The initial admin settings apply when the admin table is empty. If you override the connection string, point it at the same PostgreSQL service the backup container uses.

```sh
docker compose config --quiet
docker compose up -d --build --wait
docker compose ps
```

Caddy handles certificates and routes `/api/*`, `/sitemap.xml` and `/robots.txt` to the API. It serves uploaded WebP files from the read-only images volume and sends page requests to Angular SSR. Public HTML receives a per-response CSP nonce from Angular. Caddy adds the remaining security headers. The production Compose project is named `bestsecret` so its resources are separate from the existing development stack. Preserve the `pgdata`, `images`, `caddy_data` and `backups` volumes when updating the stack.

To import an initial catalog, mount a directory the API container user can write to so the report can be saved beside the input. On the Linux host, prepare that dedicated directory with owner UID 1654, the `.NET` image's application user.

```sh
docker compose run --rm -v "$PWD/import:/data/import" api import /data/import/catalog.json --dry-run
docker compose run --rm -v "$PWD/import:/data/import" api import /data/import/catalog.json
```

## End-to-end tests

[GitHub Actions](../.github/workflows/e2e.yml) starts a disposable production Compose project on each pull request and push to `master`. It imports a small test catalog and runs Chromium through Caddy over HTTPS. Playwright intercepts the WhatsApp navigation and compares the generated message.

To run the same tests locally, use Node 24 and Bash from the repository root. The test project uses loopback ports 18080 and 18443 and a different subnet from the default production project.

```bash
export COMPOSE_PROJECT_NAME=bestsecret-e2e-local
export COMPOSE_FILE=deploy/docker-compose.yml
COMPOSE_ENV_FILES=$(mktemp)
export COMPOSE_ENV_FILES
export E2E_ADMIN_USERNAME=e2e-admin
E2E_ADMIN_PASSWORD=$(openssl rand -hex 24)
export E2E_ADMIN_PASSWORD
cat > "$COMPOSE_ENV_FILES" <<EOF
DOMAIN=localhost
SITE__BASEURL=https://localhost:18443
HTTP_PORT=127.0.0.1:18080
HTTPS_PORT=127.0.0.1:18443
APP_SUBNET=172.29.52.0/24
APP_IP_RANGE=172.29.52.128/25
CADDY_PROXY_IP=172.29.52.2
POSTGRES_PASSWORD=$(openssl rand -hex 24)
JWT__SIGNINGKEY=$(openssl rand -hex 32)
ADMIN__USERNAME=$E2E_ADMIN_USERNAME
ADMIN__PASSWORD=$E2E_ADMIN_PASSWORD
EOF
docker compose up --build --detach --wait
docker compose cp frontend/e2e/catalog.json api:/tmp/e2e-catalog.json
docker compose exec -T api dotnet BestSecret.Api.dll import /tmp/e2e-catalog.json
(cd frontend && npm ci && npx playwright install chromium && npm run test:e2e)
docker compose down --volumes
rm -- "$COMPOSE_ENV_FILES"
```

Use `npx playwright install --with-deps chromium` to install browser system dependencies on Linux. The HTML report is in `frontend/playwright-report/`. GitHub Actions uploads the report and Compose logs on failure.

## Backups

The backup service runs daily at **02:00 UTC**. It publishes a timestamped set in the `backups` volume after both captures succeed. Each set contains `database.dump`, `images.tar` and `SHA256SUMS`. Completed sets are kept for 14 days. Catalog writes can wait while the job captures database references and images under shared table locks. The volume keeps its copies on the Docker host.

```sh
docker compose exec -T backup /bin/sh /scripts/backup.sh
docker compose logs --tail=50 backup
docker compose exec -T backup ls -1 /backups
```

To retrieve a completed set, replace the timestamped directory with the name from the last command.

```sh
docker compose cp backup:/backups/bestsecret-YYYYMMDDTHHMMSSZ-ID ./restore-set
(cd restore-set && sha256sum -c SHA256SUMS)
```

For a restore drill, use a fresh Compose project with an empty database and images volume. Start PostgreSQL before the API to avoid initializing the target schema in advance. Run the following with `restore-set` beside the Compose file. If the production project is running on the same host, use a different unused app subnet for the restore project.

```sh
export APP_SUBNET=172.29.51.0/24 APP_IP_RANGE=172.29.51.128/25 CADDY_PROXY_IP=172.29.51.2
docker compose -p bestsecret-restore up -d --wait postgres
docker compose -p bestsecret-restore exec -T postgres sh -ec \
  'pg_restore --exit-on-error --single-transaction --no-owner --no-privileges -U "$POSTGRES_USER" -d "$POSTGRES_DB"' \
  < restore-set/database.dump
docker compose -p bestsecret-restore run --rm --build --no-deps -T --entrypoint tar api \
  -xf - -C /data/images < restore-set/images.tar
```
