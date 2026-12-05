#!/usr/bin/env bash
# Membuat ulang database SiagaPanas dari nol: setup -> functions -> seed -> uji.
# Berhenti pada galat pertama. Aman dijalankan berulang (setup.sql menghapus schema public).
#
# Mode default : lewat container Docker `siagapanas-pg` (docker compose up -d), tanpa psql di host.
# Mode lokal   : USE_LOCAL_PSQL=1 memakai psql di PATH dan PGHOST/PGPORT/PGUSER/PGDATABASE/PGPASSWORD.
#
# Variabel (semua opsional):
#   PG_CONTAINER (siagapanas-pg)  PGUSER (postgres)  PGDATABASE (siagapanas)
#   USE_LOCAL_PSQL=1  PGHOST (localhost)  PGPORT (5433)  PGPASSWORD
set -euo pipefail

DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/database"
PG_CONTAINER="${PG_CONTAINER:-siagapanas-pg}"
export PGUSER="${PGUSER:-postgres}"
export PGDATABASE="${PGDATABASE:-siagapanas}"

if [ "${USE_LOCAL_PSQL:-0}" = "1" ]; then
    export PGHOST="${PGHOST:-localhost}"
    export PGPORT="${PGPORT:-5433}"
    command -v psql >/dev/null || { echo "psql tidak ditemukan di PATH" >&2; exit 1; }
    jalankan() { psql -X -q -v ON_ERROR_STOP=1 -f "$1"; }
    echo "Mode lokal: psql ke ${PGHOST}:${PGPORT}/${PGDATABASE} sebagai ${PGUSER}"
else
    command -v docker >/dev/null || { echo "docker tidak ditemukan (atau set USE_LOCAL_PSQL=1)" >&2; exit 1; }
    docker ps --format '{{.Names}}' | grep -qx "$PG_CONTAINER" \
        || { echo "Container $PG_CONTAINER tidak berjalan. Jalankan: docker compose up -d" >&2; exit 1; }
    jalankan() { docker exec -i "$PG_CONTAINER" psql -X -q -U "$PGUSER" -d "$PGDATABASE" -v ON_ERROR_STOP=1 < "$1"; }
    echo "Mode Docker: container ${PG_CONTAINER}, db ${PGDATABASE}, user ${PGUSER}"
fi

for berkas in setup.sql functions.sql seed.sql tests/uji_db.sql; do
    echo "==> $berkas"
    jalankan "$DIR/$berkas"
done
echo "Selesai: database siap."
