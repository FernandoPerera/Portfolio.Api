#!/usr/bin/env bash
# Runs on the machine: starts the image of one version and waits for the API to answer.
set -euo pipefail

tag=${1:?usage: deploy.sh <version>}
cd "$(dirname "$0")"
export COMPOSE_FILE=${COMPOSE_FILE:-compose.deploy.yaml}

# Kept in .env so that running compose by hand uses the deployed image.
touch .env
sed -i.bak '/^IMAGE_TAG=/d' .env && rm .env.bak
[ -z "$(tail -c1 .env)" ] || echo >> .env
echo "IMAGE_TAG=$tag" >> .env

docker compose pull --quiet
docker compose up -d --remove-orphans
docker compose exec -T caddy caddy reload --config /etc/caddy/Caddyfile

# The API publishes no port: it is asked from Caddy, with a host it accepts.
for _ in $(seq 30); do
    if docker compose exec -T caddy wget -q -O /dev/null --header "Host: localhost" http://api:8080/health; then
        echo "The API is healthy with $tag"
        exit 0
    fi
    sleep 2
done

docker compose logs --tail 50 api
echo "The API did not answer on /health" >&2
exit 1
