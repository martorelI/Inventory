# Sistemas: control de equipos, líneas y asignaciones

Migración a ASP.NET Core del módulo de asignaciones de `sistemas.fmp12` (FileMaker). Consolida en un solo lugar:

- equipos móviles y de cómputo (y periféricos),
- líneas celulares,
- entregas y devoluciones con historial completo y carta responsiva con folio,
- si cada equipo es **propio** o **externo** (de otra empresa, en importación temporal con su pedimento),
- a qué **departamento** pertenece y si es de **asignación** o del **pool de préstamo**.

Documentación:
- [`docs/01-analisis-filemaker.md`](docs/01-analisis-filemaker.md): cómo funciona hoy en FileMaker, problemas encontrados, mapeo de campos y preguntas abiertas.
- [`docs/02-diseno.md`](docs/02-diseno.md): modelo, reglas de negocio, arquitectura y autenticación.
- [`docs/03-despliegue-linux.md`](docs/03-despliegue-linux.md): instalación en un VPS Linux con nginx, respaldos y actualizaciones.

## Estructura

```
Sistemas.slnx
├─ src/Sistemas.Core      Dominio + EF Core (SQLite) + reglas de negocio (servicios)
│  └─ Data/Migrations     Migraciones de la base
├─ src/Sistemas.Web       Razor Pages (UI), autenticación local
├─ tests/Sistemas.Tests   Pruebas xUnit de las reglas (SQLite en memoria con las migraciones reales)
└─ deploy/                systemd, nginx, variables de entorno y script de respaldo
```

## Tecnología

- **.NET 10 (LTS)** y **EF Core 10**.
- **SQLite**: la base es un archivo; no hay servidor de base de datos que mantener. El código no depende de SQLite, así que pasar a PostgreSQL más adelante solo requiere cambiar el proveedor, regenerar la migración y copiar los datos.
- En producción: **Linux + nginx** como proxy inverso con HTTPS y la app como servicio de systemd.

## Desarrollo

Requiere el **.NET 10 SDK**.

```bash
dotnet tool restore
```

```bash
dotnet test
```

Crear el administrador inicial (solo la primera vez) y ejecutar. La base se crea sola en `src/Sistemas.Web/datos/sistemas.db`:

```bash
dotnet user-secrets init --project src/Sistemas.Web
```

```bash
dotnet user-secrets set "Inicial:AdminUsuario" "admin" --project src/Sistemas.Web
```

```bash
dotnet user-secrets set "Inicial:AdminPassword" "UnaContraseñaLarga1" --project src/Sistemas.Web
```

```bash
dotnet run --project src/Sistemas.Web
```

Cambios al modelo de datos:

```bash
dotnet ef migrations add NombreDelCambio -p src/Sistemas.Core -s src/Sistemas.Web -o Data/Migrations
```

Las migraciones se aplican solas al arrancar la app (`Database:AplicarMigraciones`, activado por omisión).

## Configuración

| Clave (`appsettings.json`) | Variable de entorno | Para qué |
|---|---|---|
| `Datos:Carpeta` | `Datos__Carpeta` | Carpeta de la base y de las llaves de sesión. Por omisión `./datos` |
| `RutaBase` | `RutaBase` | Ruta cuando se publica dentro de otro sitio (`/inventory`). Vacío = en la raíz |
| `ZonaHoraria` | `ZonaHoraria` | Zona de la empresa para "hoy" y la bitácora (`America/Tijuana`) |
| `Responsiva:Empresa`, `:Ciudad`, `:FirmaAdministracion`, `:DepositoAccesorios` | `Responsiva__Empresa`, … | Textos de las cartas. `DepositoAccesorios` vacío omite ese párrafo |
| `Inicial:AdminUsuario`, `Inicial:AdminPassword` | `Inicial__AdminUsuario`, … | Solo el primer arranque: crea el administrador si no hay usuarios. Quítalo después |

## Instalación en el servidor

En Ubuntu Server 24.04. El asistente pregunta si va en una ruta de un sitio que ya tienes en nginx (`https://dominio.com/inventory`) o en un subdominio propio, además de los datos de la empresa y el administrador. Para actualizar se vuelve a ejecutar:

```bash
curl -fsSL https://raw.githubusercontent.com/martorelI/Inventory/main/deploy/instalar-desde-github.sh | sudo bash
```

Detalles en [`docs/03-despliegue-linux.md`](docs/03-despliegue-linux.md).

Los escaneos de responsivas se guardan dentro de la base (máx. 10 MB por archivo). SQLite no tiene límite práctico de tamaño para este uso.

## Estado

Hecho:
- Modelo consolidado (una sola empresa; equipo propio o externo), reglas de entrega/devolución/préstamo/retorno.
- Búsqueda sin mayúsculas ni acentos; fechas en la zona horaria de la empresa.
- Pantallas: inicio (indicadores), equipos, líneas, empleados, departamentos, nueva entrega, devolución, asignaciones activas / préstamos vencidos (con extensión de plazo), responsivas imprimibles (entrega y devolución) con carga del escaneo firmado, catálogos, usuarios.
- 39 pruebas automatizadas; despliegue en Linux probado detrás de nginx.

Pendiente: importador desde FileMaker, autenticación con la cuenta de la empresa, autenticación en dos pasos, fotos, código de barras, exportar a Excel, avisos por correo. Detalle en `docs/01-analisis-filemaker.md`, sección 6.
