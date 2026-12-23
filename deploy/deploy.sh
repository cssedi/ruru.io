#!/usr/bin/env bash
# Runs on the server. Starts the given version, and goes back to the last good one if it doesn't come up healthy.
# Usage: deploy.sh <image tag>
set -euo pipefail
cd "$(dirname "$0")"
source config.env

secret() { aws ssm get-parameter --name "$SECRETS/$1" --with-decryption --query Parameter.Value --output text 2> /dev/null; }

write_env() {
  umask 077
  cat > .env <<EOF
API_IMAGE=$REGISTRY/ruru-api:$1
WEB_IMAGE=$REGISTRY/ruru-web:$1
SITE_ADDRESS=$DOMAIN
WEB_URL=https://$DOMAIN
EMAIL_FROM=$EMAIL_FROM
AWS_REGION=$AWS_REGION
DATA_DIR=$DATA_DIR
DB_PASSWORD=$(secret db-password)
JWT_KEY=$(secret jwt-key)
ANTHROPIC_API_KEY=$(secret anthropic-api-key || true)
EOF
}

healthy() {
  for _ in $(seq 30); do
    docker compose exec -T web wget -q -O /dev/null http://api:8080/api/health && return 0
    sleep 2
  done
  return 1
}

export AWS_REGION
mountpoint -q "$DATA_DIR" || { echo "The data disk isn't mounted at $DATA_DIR; stopping so nothing is written to the wrong place." >&2; exit 1; }
mkdir -p "$DATA_DIR"/{postgres,keys,caddy}
chown 1654:1654 "$DATA_DIR/keys" # the user the API container runs as

previous=$(cat current-version 2> /dev/null || true)
aws ecr get-login-password | docker login --username AWS --password-stdin "$REGISTRY" 2> /dev/null

write_env "$1"
docker compose pull --quiet
docker compose up --detach --wait db
[ -z "$previous" ] || ./backup.sh "before-$1"

if docker compose run --rm -T api --migrate && docker compose up --detach --remove-orphans && healthy; then
  echo "$1" > current-version
  docker image prune --all --force > /dev/null
  echo "Running $1"
  exit 0
fi

echo "Version $1 didn't start. Last lines from the API:" >&2
docker compose logs --tail 40 api >&2 || true
if [ -n "$previous" ]; then
  # Database changes stay in place; the backup taken above is there if they have to be undone.
  write_env "$previous"
  docker compose up --detach
  echo "Went back to $previous" >&2
fi
exit 1
