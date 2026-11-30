#!/usr/bin/env bash
# Instala o actualiza Sistemas directamente desde GitHub (Ubuntu Server 24.04 x64), con asistente.
#
#   curl -fsSL https://raw.githubusercontent.com/martorelI/Inventory/main/deploy/instalar-desde-github.sh | sudo bash
#
# Pregunta dominio, correo, datos de la empresa y administrador; descarga el código, lo compila
# (autocontenido) y ejecuta deploy/instalar.sh. Convive con otros sitios de nginx (p. ej. una landing):
# agrega su propio server block para el dominio que indiques, sin tocar los demás.
set -euo pipefail

REPO="${SISTEMAS_REPO:-https://github.com/martorelI/Inventory.git}"
RAMA="${SISTEMAS_RAMA:-main}"
ENV_FILE=/etc/sistemas/sistemas.env
SITIO=/etc/nginx/sites-available/sistemas
DOTNET_DIR=/var/cache/sistemas/dotnet

paso() { printf '\n\033[1m==> %s\033[0m\n' "$*"; }
falla() { printf '\033[31mERROR: %s\033[0m\n' "$*" >&2; exit 1; }

[[ $EUID -eq 0 ]] || falla "ejecútalo con sudo."
[[ "$(uname -m)" == "x86_64" ]] || falla "solo x64."
[[ -r /dev/tty ]] || falla "se necesita una terminal para el asistente."
. /etc/os-release
[[ "${ID:-}" == "ubuntu" ]] || falla "probado solo en Ubuntu Server 24.04."
[[ "${VERSION_ID:-}" == "24.04" ]] || echo "Aviso: probado en Ubuntu 24.04; tienes $PRETTY_NAME."

# pregunta "Texto" "valor por omisión"  -> imprime la respuesta (lee de la terminal, no del pipe de curl)
pregunta() {
    local r
    read -r -p "$1${2:+ [$2]}: " r < /dev/tty
    printf '%s' "${r:-$2}"
}
# Escapa para EnvironmentFile de systemd (entre comillas dobles).
entrecomillar() {
    local v="${1//\\/\\\\}"; v="${v//\"/\\\"}"; v="${v//\$/\\\$}"; v="${v//\`/\\\`}"
    printf '"%s"' "$v"
}

# ---------------------------------------------------------------- asistente
paso "Asistente de instalación"
DOMINIO_ACTUAL=""
[[ -f "$SITIO" ]] && DOMINIO_ACTUAL="$(awk '/server_name/ {gsub(";",""); print $2; exit}' "$SITIO")"
[[ -n "$DOMINIO_ACTUAL" ]] && echo "Instalación existente detectada en $DOMINIO_ACTUAL: se actualizará."

while :; do
    DOMINIO="$(pregunta "Dominio para Sistemas (p. ej. sistemas.tudominio.com)" "$DOMINIO_ACTUAL")"
    DOMINIO="${DOMINIO,,}"
    [[ "$DOMINIO" =~ ^[a-z0-9]([a-z0-9-]*[a-z0-9])?(\.[a-z0-9]([a-z0-9-]*[a-z0-9])?)+$ ]] \
        || { echo "  Dominio no válido."; continue; }
    # ¿Ya lo usa otro sitio de nginx (la landing)? Ese dominio no se puede compartir: usa un subdominio.
    OCUPADO="$(grep -rlsE "server_name[^;]*[[:space:]]${DOMINIO//./\\.}([[:space:];]|$)" \
        /etc/nginx/sites-enabled /etc/nginx/conf.d 2>/dev/null \
        | while read -r f; do [[ "$(readlink -f "$f")" == "$SITIO" ]] || echo "$f"; done || true)"
    if [[ -n "$OCUPADO" ]]; then
        echo "  $DOMINIO ya lo usa otro sitio de nginx ($OCUPADO). Usa un subdominio, p. ej. sistemas.$DOMINIO"
        continue
    fi
    break
done

IP_DNS="$(getent ahostsv4 "$DOMINIO" | awk 'NR==1{print $1}' || true)"
IP_PUB="$(curl -fs4 --max-time 5 https://api.ipify.org || true)"
if [[ -z "$IP_DNS" ]]; then
    echo "  Aviso: $DOMINIO no resuelve todavía. Crea el registro A hacia ${IP_PUB:-este servidor} antes de seguir."
elif [[ -n "$IP_PUB" && "$IP_DNS" != "$IP_PUB" ]]; then
    echo "  Aviso: $DOMINIO apunta a $IP_DNS, pero este servidor es $IP_PUB. certbot fallará si no coincide."
fi

CORREO="$(pregunta "Correo para avisos del certificado (opcional)" "")"

PASSWORD_GENERADA=""
if [[ -f "$ENV_FILE" ]]; then
    echo "Configuración existente en $ENV_FILE: se conserva (edítala a mano si quieres cambiarla)."
else
    EMPRESA="$(pregunta "Nombre de la empresa (aparece en las cartas responsivas)" "Mi Empresa S.A. de C.V.")"
    CIUDAD="$(pregunta "Ciudad y estado" "Ensenada, Baja California")"
    FIRMA="$(pregunta "Quién firma por la empresa en las cartas" "Administración")"
    while :; do
        ZONA="$(pregunta "Zona horaria" "America/Tijuana")"
        [[ -f "/usr/share/zoneinfo/$ZONA" ]] && break
        echo "  Zona no válida (ejemplos: America/Tijuana, America/Mexico_City, America/Monterrey)."
    done
    ADMIN="$(pregunta "Usuario administrador" "admin")"
    while :; do
        read -r -s -p "Contraseña del administrador (Enter = generar una): " PASS < /dev/tty; echo
        if [[ -z "$PASS" ]]; then
            PASS="Si1$(openssl rand -base64 24 | tr -dc 'A-Za-z0-9' | head -c 15)"
            PASSWORD_GENERADA="$PASS"
            break
        fi
        if [[ ${#PASS} -lt 10 || ! "$PASS" =~ [A-Z] || ! "$PASS" =~ [a-z] || ! "$PASS" =~ [0-9] ]]; then
            echo "  Mínimo 10 caracteres, con mayúscula, minúscula y número."; continue
        fi
        if [[ "$PASS" == *[\$\`\"\\\']* ]]; then
            echo "  Sin los caracteres \$ \` \" \\ ' (se puede cambiar después desde la app)."; continue
        fi
        read -r -s -p "Repítela: " PASS2 < /dev/tty; echo
        [[ "$PASS" == "$PASS2" ]] && break
        echo "  No coinciden."
    done
fi

echo
echo "Dominio:  $DOMINIO"
[[ -n "${EMPRESA:-}" ]] && echo "Empresa:  $EMPRESA ($CIUDAD, $ZONA)" && echo "Admin:    $ADMIN"
[[ "$(pregunta "¿Continuar? (s/n)" "s")" =~ ^[sSyY] ]] || falla "cancelado."

# ---------------------------------------------------------------- compilación
paso "Herramientas de compilación"
export DEBIAN_FRONTEND=noninteractive
apt-get update -qq
apt-get install -y -qq git curl ca-certificates libicu74 openssl > /dev/null
if ! "$DOTNET_DIR/dotnet" --list-sdks 2>/dev/null | grep -q '^10\.'; then
    mkdir -p "$DOTNET_DIR"
    curl -fsSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh
    bash /tmp/dotnet-install.sh --channel 10.0 --install-dir "$DOTNET_DIR" > /dev/null
    rm -f /tmp/dotnet-install.sh
fi
export DOTNET_ROOT="$DOTNET_DIR" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_CLI_HOME=/var/cache/sistemas
export NUGET_PACKAGES=/var/cache/sistemas/nuget

TRABAJO="$(mktemp -d)"
trap 'rm -rf "$TRABAJO"' EXIT

paso "Descargando el código ($RAMA)"
git clone -q --depth 1 --branch "$RAMA" "$REPO" "$TRABAJO/src"
echo "Versión: $(git -C "$TRABAJO/src" log -1 --format='%h %s')"

paso "Compilando (puede tardar unos minutos)"
"$DOTNET_DIR/dotnet" publish "$TRABAJO/src/src/Sistemas.Web" -c Release -r linux-x64 --self-contained \
    -o "$TRABAJO/paquete/app" -nologo -v quiet \
    || falla "la compilación falló."
cp -r "$TRABAJO/src/deploy" "$TRABAJO/paquete/"
cp "$TRABAJO/src/deploy/instalar.sh" "$TRABAJO/paquete/"

# ---------------------------------------------------------------- configuración + instalación
if [[ ! -f "$ENV_FILE" ]]; then
    mkdir -p /etc/sistemas
    umask 077
    cat > "$ENV_FILE" <<EOF
# /etc/sistemas/sistemas.env  (chmod 600, dueño root). Generado por el asistente.
Responsiva__Empresa=$(entrecomillar "$EMPRESA")
Responsiva__Ciudad=$(entrecomillar "$CIUDAD")
Responsiva__FirmaAdministracion=$(entrecomillar "$FIRMA")
ZonaHoraria=$ZONA

# Solo para el primer arranque: crea el administrador si no hay usuarios.
# Después de entrar, BORRA estas dos líneas y ejecuta: sudo systemctl restart sistemas
Inicial__AdminUsuario=$(entrecomillar "$ADMIN")
Inicial__AdminPassword=$(entrecomillar "$PASS")
EOF
    umask 022
fi

bash "$TRABAJO/paquete/instalar.sh" "$DOMINIO" "$CORREO"

if [[ -n "${ADMIN:-}" ]]; then
    echo
    echo "Administrador:  $ADMIN${PASSWORD_GENERADA:+  /  contraseña: $PASSWORD_GENERADA}"
    echo "Después de entrar, borra las líneas Inicial__ de $ENV_FILE y ejecuta: sudo systemctl restart sistemas"
fi
echo "Para actualizar más adelante, vuelve a ejecutar el mismo comando."
