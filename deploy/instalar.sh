#!/usr/bin/env bash
# Instala o actualiza Sistemas en Ubuntu Server 24.04 (x64) con nginx.
#
#   sudo ./instalar.sh sistemas.tudominio.com [correo@para-avisos-del-certificado]
#
# Con RutaBase=/inventory en /etc/sistemas/sistemas.env se publica dentro del sitio existente de ese dominio
# (https://dominio.com/inventory) en lugar de crear un sitio propio.
#
# Espera esta estructura (la del paquete de instalación):
#   ./app/      publicación autocontenida (dotnet publish -r linux-x64 --self-contained)
#   ./deploy/   sistemas.service, nginx-sistemas.conf, sistemas.env.ejemplo, respaldo.sh
#
# Es seguro ejecutarlo de nuevo para actualizar: respalda la base, reemplaza la app y conserva
# la configuración (/etc/sistemas/sistemas.env), los datos y el certificado.
set -euo pipefail

DOMINIO="${1:-}"
CORREO="${2:-}"
ORIGEN="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
APP=/opt/sistemas/app
DATOS=/var/lib/sistemas
ENV_FILE=/etc/sistemas/sistemas.env
RESPALDOS=/var/backups/sistemas
PUERTO=5080

paso() { printf '\n\033[1m==> %s\033[0m\n' "$*"; }
falla() { printf '\033[31mERROR: %s\033[0m\n' "$*" >&2; exit 1; }

[[ $EUID -eq 0 ]] || falla "ejecútalo con sudo."
[[ -n "$DOMINIO" ]] || falla "uso: sudo ./instalar.sh sistemas.tudominio.com [correo]"
[[ -x "$ORIGEN/app/Sistemas.Web" ]] || falla "no encuentro $ORIGEN/app/Sistemas.Web (¿descomprimiste el paquete completo?)"
[[ -f "$ORIGEN/deploy/sistemas.service" ]] || falla "no encuentro $ORIGEN/deploy/"

paso "Paquetes del sistema"
export DEBIAN_FRONTEND=noninteractive
apt-get update -qq
apt-get install -y -qq sqlite3 tzdata libicu74 nginx certbot python3-certbot-nginx curl openssl > /dev/null

paso "Usuario y carpetas"
id sistemas &> /dev/null || useradd --system --no-create-home --shell /usr/sbin/nologin sistemas
mkdir -p "$APP" "$DATOS" /etc/sistemas "$RESPALDOS"
chown sistemas:sistemas "$DATOS" && chmod 750 "$DATOS"
chmod 700 "$RESPALDOS"
install -m 755 "$ORIGEN/deploy/respaldo.sh" /opt/sistemas/respaldo.sh

if [[ -f "$DATOS/sistemas.db" ]]; then
    paso "Respaldo antes de actualizar"
    /opt/sistemas/respaldo.sh "$RESPALDOS" 30
fi

paso "Aplicación"
systemctl stop sistemas 2> /dev/null || true
find "$APP" -mindepth 1 -delete
cp -a "$ORIGEN/app/." "$APP/"
rm -f "$APP/appsettings.Development.json"
chown -R root:root "$APP"
chmod 755 "$APP/Sistemas.Web"

PASSWORD_INICIAL=""
if [[ ! -f "$ENV_FILE" ]]; then
    paso "Configuración inicial ($ENV_FILE)"
    # Contraseña aleatoria que cumple la política (mayúscula, minúscula, número, 10+ caracteres).
    PASSWORD_INICIAL="Si1$(openssl rand -base64 24 | tr -dc 'A-Za-z0-9' | head -c 15)"
    sed -e "s|^Inicial__AdminPassword=.*|Inicial__AdminPassword=$PASSWORD_INICIAL|" \
        "$ORIGEN/deploy/sistemas.env.ejemplo" > "$ENV_FILE"
fi
chown root:root "$ENV_FILE" && chmod 600 "$ENV_FILE"

if [[ ! -f /etc/cron.d/sistemas-respaldo ]]; then
    echo "15 2 * * * root /opt/sistemas/respaldo.sh $RESPALDOS 30" > /etc/cron.d/sistemas-respaldo
fi

paso "Servicio systemd"
install -m 644 "$ORIGEN/deploy/sistemas.service" /etc/systemd/system/sistemas.service
systemctl daemon-reload
systemctl enable --now sistemas > /dev/null
for _ in $(seq 1 30); do
    curl -fs -o /dev/null "http://127.0.0.1:$PUERTO/Cuenta/Login" && break
    sleep 1
done
curl -fs -o /dev/null "http://127.0.0.1:$PUERTO/Cuenta/Login" \
    || falla "la aplicación no respondió. Revisa: journalctl -u sistemas -n 50 --no-pager"

# Si /etc/sistemas/sistemas.env tiene RutaBase=/algo, la app va dentro de un sitio que ya existe
# (https://dominio/algo): se agrega un "include" a ese sitio y no se crea sitio ni certificado propio.
RUTA="$(sed -nE 's/^RutaBase="?([^"]*)"?$/\1/p' "$ENV_FILE" | tail -1)"
RUTA="${RUTA%/}"

if [[ -n "$RUTA" ]]; then
    paso "nginx: agregando $RUTA al sitio existente de $DOMINIO"
    DOM_RE="${DOMINIO//./\\.}"
    ARCHIVO_SITIO=""
    for f in /etc/nginx/sites-enabled/* /etc/nginx/conf.d/*.conf; do
        [[ -e "$f" ]] || continue
        real="$(readlink -f "$f")"
        [[ "$real" == /etc/nginx/sites-available/sistemas ]] && continue
        if grep -qE "^[[:space:]]*server_name[^;]*[[:space:]]$DOM_RE([[:space:];]|$)" "$real"; then
            ARCHIVO_SITIO="$real"; break
        fi
    done
    [[ -n "$ARCHIVO_SITIO" ]] || falla "no encontré en nginx un sitio con server_name $DOMINIO."
    grep -qE 'listen[^;]*443' "$ARCHIVO_SITIO" \
        || echo "Aviso: $ARCHIVO_SITIO no tiene HTTPS (443). Para agregarlo: sudo certbot --nginx -d $DOMINIO"

    SNIPPET=/etc/nginx/snippets/sistemas.conf
    mkdir -p /etc/nginx/snippets
    cat > "$SNIPPET" <<FIN
# Sistemas publicado en $DOMINIO$RUTA (generado por instalar.sh; se reescribe al actualizar).
location = $RUTA { return 301 $RUTA/; }
# ^~ para que las reglas de la landing (p. ej. caché de .css/.js) no atrapen estas rutas.
location ^~ $RUTA/ {
    proxy_pass         http://127.0.0.1:$PUERTO;
    proxy_http_version 1.1;
    proxy_set_header   Host              \$host;
    proxy_set_header   X-Forwarded-For   \$proxy_add_x_forwarded_for;
    proxy_set_header   X-Forwarded-Proto \$scheme;
    proxy_read_timeout 60s;
    client_max_body_size 12m;   # cartas firmadas escaneadas de hasta 10 MB
}
FIN
    if ! grep -q 'include snippets/sistemas.conf;' "$ARCHIVO_SITIO"; then
        COPIA="$RESPALDOS/nginx-$(basename "$ARCHIVO_SITIO")-$(date +%Y%m%d-%H%M%S)"
        cp -a "$ARCHIVO_SITIO" "$COPIA"
        sed -i -E "/^[[:space:]]*server_name[^;]*[[:space:]]$DOM_RE([[:space:];]|\$)/a\\    include snippets/sistemas.conf;  # Sistemas ($RUTA)" "$ARCHIVO_SITIO"
        if ! nginx -t 2> /dev/null; then
            cp -a "$COPIA" "$ARCHIVO_SITIO"
            nginx -t || true
            falla "nginx rechazó el cambio; dejé $ARCHIVO_SITIO como estaba. ¿Ya existe un location $RUTA en ese sitio?"
        fi
        echo "Modificado: $ARCHIVO_SITIO (copia original en $COPIA)"
    fi
    nginx -t 2>&1 | tail -1
    systemctl reload nginx
    URL="https://$DOMINIO$RUTA/"
else
    paso "Certificado HTTPS ($DOMINIO)"
    if [[ ! -f "/etc/letsencrypt/live/$DOMINIO/fullchain.pem" ]]; then
        if [[ -n "$CORREO" ]]; then CUENTA=(--email "$CORREO"); else CUENTA=(--register-unsafely-without-email); fi
        certbot certonly --nginx -d "$DOMINIO" --non-interactive --agree-tos "${CUENTA[@]}" \
            || falla "certbot no pudo obtener el certificado. ¿El DNS de $DOMINIO ya apunta a este servidor y el puerto 80 está abierto?"
    else
        echo "Ya existe; certbot lo renueva solo."
    fi

    paso "Sitio nginx"
    SITIO=/etc/nginx/sites-available/sistemas
    sed "s/sistemas\.ejemplo\.com/$DOMINIO/g" "$ORIGEN/deploy/nginx-sistemas.conf" > "$SITIO"
    if [[ ! -f /proc/net/if_inet6 ]]; then
        sed -i '/listen \[::\]/d' "$SITIO"   # servidor sin IPv6
    fi
    ln -sf "$SITIO" /etc/nginx/sites-enabled/sistemas
    nginx -t 2>&1 | tail -1
    systemctl reload nginx
    URL="https://$DOMINIO"
fi

if command -v ufw &> /dev/null && ufw status | grep -q "Status: active"; then
    ufw allow 'Nginx Full' > /dev/null
fi

paso "Listo"
echo "URL:        $URL"
echo "Logs:       journalctl -u sistemas -f"
echo "Respaldos:  $RESPALDOS (diario 02:15, 30 días)"
if [[ -n "$PASSWORD_INICIAL" ]]; then
    echo
    echo "Administrador inicial:  usuario 'admin', contraseña '$PASSWORD_INICIAL'"
    echo "1. Entra y cámbiala (botón Contraseña)."
    echo "2. Borra las líneas Inicial__ de $ENV_FILE y ejecuta: sudo systemctl restart sistemas"
    echo "3. Edita también Responsiva__Empresa (nombre de la empresa en las cartas) en ese archivo."
fi
