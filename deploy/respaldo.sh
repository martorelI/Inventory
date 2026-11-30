#!/usr/bin/env bash
# Respaldo en caliente de la base SQLite (seguro aunque la app esté escribiendo).
# Uso: respaldo.sh [carpeta_destino] [dias_a_conservar]
# Cron diario sugerido (/etc/cron.d/sistemas-respaldo):
#   15 2 * * * root /opt/sistemas/respaldo.sh /var/backups/sistemas 30
set -euo pipefail

BASE="${BASE:-/var/lib/sistemas/sistemas.db}"
DESTINO="${1:-/var/backups/sistemas}"
DIAS="${2:-30}"

mkdir -p "$DESTINO"
chmod 700 "$DESTINO"
ARCHIVO="$DESTINO/sistemas-$(date +%Y%m%d-%H%M%S).db"

sqlite3 "$BASE" ".backup '$ARCHIVO'"
RESULTADO="$(sqlite3 "$ARCHIVO" 'PRAGMA integrity_check;')"
if [[ "$RESULTADO" != "ok" ]]; then
    echo "El respaldo $ARCHIVO no pasó la verificación de integridad: $RESULTADO" >&2
    exit 1
fi
gzip "$ARCHIVO"
find "$DESTINO" -name 'sistemas-*.db.gz' -mtime +"$DIAS" -delete
echo "Respaldo listo: $ARCHIVO.gz"
