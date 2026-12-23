#!/usr/bin/env bash
# Runs on the server, every night and before each deploy. Copies the whole database to S3, where it's kept for 30 days.
# Usage: backup.sh [label]
set -euo pipefail
cd "$(dirname "$0")"
source config.env
export AWS_REGION

file="ruru-$(date -u +%Y-%m-%dT%H%M%SZ)${1:+-$1}.dump"
docker compose exec -T db pg_dump --username ruru --format custom ruru | aws s3 cp --only-show-errors - "s3://$BUCKET/backups/$file"
echo "Backed up to $file"
