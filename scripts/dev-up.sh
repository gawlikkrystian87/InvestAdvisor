#!/usr/bin/env sh
set -eu

repository_root=$(CDPATH= cd -- "$(dirname -- "$0")/.." && pwd)
secret_path="$repository_root/deploy/secrets/postgres_password"

if [ ! -s "$secret_path" ]; then
    mkdir -p "$(dirname "$secret_path")"
    (umask 077 && head -c 32 /dev/urandom | base64 | tr -d '\n' > "$secret_path")
fi

cd "$repository_root"
docker compose --env-file deploy/env.example -f deploy/compose.yaml up --build "$@"
