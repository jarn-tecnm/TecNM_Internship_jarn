#!/usr/bin/env bash
# Crea un servidor PostgreSQL descartable; no usa la base del desarrollador.
set -euo pipefail
root=$(cd "$(dirname "$0")/../.." && pwd)
cd "$root"
command -v docker >/dev/null
command -v dotnet >/dev/null
container="research-auth-test-$(date +%s)-$$"
password="isolated-test-$RANDOM-$RANDOM"
cleanup() { docker rm -f "$container" >/dev/null 2>&1 || true; }
trap cleanup EXIT
docker run -d --name "$container" -e POSTGRES_PASSWORD="$password" -p 127.0.0.1::5432 postgres:17 >/dev/null
for attempt in {1..60}; do
    if docker exec "$container" pg_isready -U postgres >/dev/null 2>&1; then break; fi
    sleep 1
done
docker exec -i "$container" psql -U postgres -d postgres -v ON_ERROR_STOP=1 < TecNM_Research_Backend_v1/Docs/DataBase/install_tecnm_research_db.sql >/dev/null
docker exec "$container" psql -U postgres -d postgres -v ON_ERROR_STOP=1 -c 'ALTER DATABASE tecnm_research_db RENAME TO research_auth_isolated' >/dev/null
port=$(docker port "$container" 5432/tcp | sed -n 's/^127\.0\.0\.1://p')
export RESEARCH_TEST_DATABASE="Host=127.0.0.1;Port=$port;Database=research_auth_isolated;Username=postgres;Password=$password;Pooling=false"
dotnet test TecNM_Research_Backend_v1.Tests/TecNM.Research.Tests.csproj
