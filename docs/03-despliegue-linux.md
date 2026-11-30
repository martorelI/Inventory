# Despliegue en Linux (VPS con nginx)

```
Internet ──HTTPS──▶ nginx (443, certificado Let's Encrypt)
                      │  proxy_pass, X-Forwarded-Proto / X-Forwarded-For
                      ▼
               127.0.0.1:5080  servicio systemd "sistemas" (usuario sin privilegios)
                      │
                      ▼
               /var/lib/sistemas/
                 ├─ sistemas.db (+ -wal, -shm)   base SQLite
                 └─ llaves/                      llaves de la cookie de sesión
```

- La app se publica **autocontenida**: el VPS no necesita tener .NET instalado.
- Solo nginx queda expuesto; la app escucha en `127.0.0.1`.
- Al arrancar, la app crea la base si no existe y aplica las migraciones pendientes.
- Consumo medido: unos 165 MB de RAM para la app; SQLite no agrega ningún proceso.

## Instalación rápida (Ubuntu Server 24.04 x64)

Desde GitHub, con asistente (descarga, compila e instala). Puede publicarse en una ruta de un sitio existente (`https://dominio.com/inventory`: agrega `include snippets/sistemas.conf;` a ese sitio, guardando una copia del original en `/var/backups/sistemas`) o en un subdominio propio con su certificado. Para actualizar se ejecuta de nuevo:

```bash
curl -fsSL https://raw.githubusercontent.com/martorelI/Inventory/main/deploy/instalar-desde-github.sh | sudo bash
```

O, con un paquete ya compilado:

Con el DNS del dominio apuntando al VPS y los puertos 80 y 443 abiertos, desde la carpeta del paquete de instalación (que contiene `app/`, `deploy/` e `instalar.sh`):

```bash
sudo ./instalar.sh sistemas.tudominio.com tu@correo.com
```

El script hace los pasos 2 a 6 y 8 de esta guía:
- instala los paquetes del sistema;
- crea el usuario y las carpetas, y copia la app;
- genera `/etc/sistemas/sistemas.env` con una contraseña de administrador aleatoria, que muestra al final;
- instala el servicio, obtiene el certificado con certbot y configura nginx;
- programa el respaldo diario.

Para **actualizar** se ejecuta igual con un paquete nuevo: respalda la base antes de reemplazar la app y conserva la configuración, los datos y el certificado. Después, sigue el paso 7 (primer acceso).

Para armar el paquete desde el código:

```bash
dotnet publish src/Sistemas.Web -c Release -r linux-x64 --self-contained -o paquete/app && cp -r deploy paquete/ && cp deploy/instalar.sh paquete/
```

Los pasos manuales siguientes explican qué hace el script, por si prefieres hacerlo a mano o algo falla.

Archivos de referencia en `deploy/`:

| Archivo | Destino en el VPS |
|---|---|
| `sistemas.service` | `/etc/systemd/system/sistemas.service` |
| `sistemas.env.ejemplo` | `/etc/sistemas/sistemas.env` |
| `nginx-sistemas.conf` | `/etc/nginx/sites-available/sistemas` |
| `respaldo.sh` | `/opt/sistemas/respaldo.sh` |
| `instalar.sh` | Se ejecuta desde el paquete; no se copia |

Todo esto se probó publicando para `linux-x64`, corriendo como usuario `sistemas` detrás de nginx 1.24 con HTTPS, en Ubuntu 24.04.

## 1. Publicar (en tu equipo)

```bash
dotnet publish src/Sistemas.Web -c Release -r linux-x64 --self-contained -o publish
```

Si el VPS es ARM (p. ej. Ampere), usa `-r linux-arm64`.

## 2. Preparar el VPS (una sola vez)

Paquetes. `tzdata` y `libicu` suelen venir instalados; la app los necesita para la zona horaria y el formato de fechas en español:

```bash
sudo apt install sqlite3 tzdata libicu-dev certbot python3-certbot-nginx
```

Usuario y carpetas:

```bash
sudo useradd --system --no-create-home --shell /usr/sbin/nologin sistemas
```

```bash
sudo mkdir -p /opt/sistemas/app /var/lib/sistemas /etc/sistemas /var/backups/sistemas
```

```bash
sudo chown sistemas:sistemas /var/lib/sistemas && sudo chmod 750 /var/lib/sistemas
```

Firewall (si usas ufw):

```bash
sudo ufw allow OpenSSH && sudo ufw allow 'Nginx Full' && sudo ufw enable
```

## 3. Copiar la aplicación

Desde tu equipo:

```bash
rsync -a --delete publish/ usuario@tu-vps:/tmp/sistemas-publish/
```

En el VPS:

```bash
sudo rsync -a --delete /tmp/sistemas-publish/ /opt/sistemas/app/
```

```bash
sudo cp deploy/respaldo.sh /opt/sistemas/respaldo.sh && sudo chmod 755 /opt/sistemas/respaldo.sh
```

(Copia también la carpeta `deploy/` del repositorio al VPS para tener a mano los archivos de configuración.)

## 4. Configuración

```bash
sudo cp deploy/sistemas.env.ejemplo /etc/sistemas/sistemas.env && sudo chmod 600 /etc/sistemas/sistemas.env
```

Edita `/etc/sistemas/sistemas.env`: nombre de la empresa, ciudad, firmante de las cartas y el **administrador inicial** (`Inicial__AdminUsuario` / `Inicial__AdminPassword`, mínimo 10 caracteres con mayúscula, minúscula y número).

## 5. Servicio

```bash
sudo cp deploy/sistemas.service /etc/systemd/system/ && sudo systemctl daemon-reload
```

```bash
sudo systemctl enable --now sistemas
```

Revisar que arrancó (debe decir `Now listening on: http://127.0.0.1:5080`):

```bash
sudo journalctl -u sistemas -n 50 --no-pager
```

## 6. nginx y HTTPS

1. Crea un registro DNS `A` (p. ej. `sistemas.tudominio.com`) que apunte a la IP del VPS.
2. Obtén el certificado. Con nginx corriendo, certbot lo solicita sin tocar tus otros sitios:
   ```bash
   sudo certbot certonly --nginx -d sistemas.tudominio.com
   ```
3. Instala el sitio, cambiando `sistemas.ejemplo.com` por tu dominio (aparece 4 veces):
   ```bash
   sudo sed 's/sistemas.ejemplo.com/sistemas.tudominio.com/g' deploy/nginx-sistemas.conf | sudo tee /etc/nginx/sites-available/sistemas > /dev/null
   ```
   ```bash
   sudo ln -s /etc/nginx/sites-available/sistemas /etc/nginx/sites-enabled/sistemas
   ```
   ```bash
   sudo nginx -t && sudo systemctl reload nginx
   ```
4. La renovación del certificado es automática (certbot instala su propio temporizador).

Notas:
- Si `nginx -t` dice `Address family not supported by protocol`, tu VPS no tiene IPv6: borra las líneas `listen [::]...`.
- En nginx 1.25.1 o más nuevo puedes cambiar `listen 443 ssl http2;` por `listen 443 ssl;` + `http2 on;` para quitar un aviso. Ambas funcionan.
- Para que solo se pueda entrar desde la planta, descomenta `allow <IP pública de la planta>; deny all;` en el archivo del sitio.

## 7. Primer acceso

1. Entra a `https://sistemas.tudominio.com` con el administrador inicial.
2. Cambia su contraseña (botón **Contraseña**).
3. **Borra** las líneas `Inicial__...` de `/etc/sistemas/sistemas.env` y reinicia: `sudo systemctl restart sistemas`.
4. Captura departamentos y tipos en **Administración → Catálogos** y las cuentas del equipo en **Administración → Usuarios**.

## 8. Respaldos

`respaldo.sh` usa `sqlite3 .backup`, que es seguro aunque la app esté escribiendo. Además verifica la integridad de la copia, la comprime y borra las de más de N días.

```bash
echo '15 2 * * * root /opt/sistemas/respaldo.sh /var/backups/sistemas 30' | sudo tee /etc/cron.d/sistemas-respaldo
```

**Copia los respaldos fuera del VPS** (rclone a un almacenamiento externo, o `rsync` a un equipo de la planta). Contienen datos personales de empleados: cífralos si salen a un servicio externo.

Restaurar:

```bash
sudo systemctl stop sistemas
```

```bash
sudo rm -f /var/lib/sistemas/sistemas.db-wal /var/lib/sistemas/sistemas.db-shm
```

```bash
gunzip -c /var/backups/sistemas/sistemas-AAAAMMDD-HHMMSS.db.gz | sudo -u sistemas tee /var/lib/sistemas/sistemas.db > /dev/null
```

```bash
sudo systemctl start sistemas
```

## 9. Actualizar a una versión nueva

1. Respalda: `sudo /opt/sistemas/respaldo.sh /var/backups/sistemas 30`
2. Publica y copia como en los pasos 1 y 3.
3. `sudo systemctl restart sistemas`. Si la versión trae cambios de base de datos, se aplican solos al arrancar.
4. Revisa `sudo journalctl -u sistemas -n 50 --no-pager`.

Para regresar a la versión anterior: copia la publicación anterior y restaura el respaldo del paso 1.

## 10. Seguridad

- La app corre con un usuario sin shell y systemd solo le permite escribir en `/var/lib/sistemas`.
- Las llaves de la cookie (`/var/lib/sistemas/llaves`) se guardan sin cifrar, protegidas por permisos (`600`, dueño `sistemas`). Por eso la app registra un aviso de Data Protection al arrancar; es esperado. Quien pueda leer esa carpeta podría falsificar sesiones: no la incluyas en copias públicas.
- Con acceso desde internet, considera: restricción por IP en nginx o una VPN, y autenticación en dos pasos (pendiente en la app).
- `/etc/sistemas/sistemas.env` debe quedar con permisos `600`.

## Problemas comunes

| Síntoma | Causa probable |
|---|---|
| `502 Bad Gateway` | El servicio no está corriendo: `sudo systemctl status sistemas` y `journalctl -u sistemas` |
| Las redirecciones (p. ej. al iniciar sesión) salen con `http://` y dan un salto de más | Falta `proxy_set_header X-Forwarded-Proto $scheme;` en nginx |
| `413 Request Entity Too Large` al subir una carta | Falta `client_max_body_size 12m;` en nginx |
| Las fechas de "hoy" o los préstamos vencidos están corridos un día | Falta `tzdata` en el VPS, o `ZonaHoraria` no es `America/Tijuana` |
| `SQLite Error 14: unable to open database file` | Permisos de `/var/lib/sistemas` (dueño `sistemas`) o `Datos__Carpeta` mal escrita |
| Todos pierden la sesión en cada reinicio | La carpeta `llaves` no se puede escribir o no está dentro de `Datos__Carpeta` |
