# Sistemas: control de equipos, líneas y asignaciones

Migración a ASP.NET Core del módulo de asignaciones de `sistemas.fmp12` (FileMaker). Consolida en un solo lugar:

- equipos móviles y de cómputo (y periféricos),
- líneas celulares,
- entregas y devoluciones con historial completo y carta responsiva con folio,
- si cada equipo es **propio** o **externo** (de otra empresa, en importación temporal con su pedimento),
- a qué **departamento** pertenece y si es de **asignación** o del **pool de préstamo**.

Documentación:
- [`docs/01-analisis-filemaker.md`](docs/01-analisis-filemaker.md): cómo funciona hoy en FileMaker, problemas encontrados, mapeo de campos y preguntas abiertas.
- [`docs/02-diseno.md`](docs/02-diseno.md): modelo, reglas de negocio, arquitectura y plan de Active Directory.

## Estructura

```
Sistemas.slnx
├─ src/Sistemas.Core      Dominio + EF Core + reglas de negocio (servicios)
│  └─ Data/Migrations     Migraciones de SQL Server
├─ src/Sistemas.Web       Razor Pages (UI), autenticación local
├─ tests/Sistemas.Tests   Pruebas xUnit de las reglas
└─ db/Inicial.sql         Script SQL idempotente generado de las migraciones
```

## Requisitos

- Windows Server con **SQL Server Express** (2019 o posterior).
- **.NET 10 SDK** para compilar; en el servidor basta el **ASP.NET Core 10 Hosting Bundle** (incluye el módulo de IIS).

## Desarrollo

```bash
dotnet tool restore
```

```bash
dotnet test
```

Ejecutar contra SQL Server Express local (la cadena por defecto es `Server=.\SQLEXPRESS;Database=Sistemas;Trusted_Connection=True`). En *Development* la aplicación aplica las migraciones al arrancar:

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

Para probar **sin SQL Server**, hay un modo SQLite que crea la base sin migraciones (solo para pruebas):

```bash
Database__Provider=Sqlite ConnectionStrings__Sistemas="Data Source=demo.db" Inicial__AdminUsuario=admin Inicial__AdminPassword=Prueba12345 dotnet run --project src/Sistemas.Web
```

En PowerShell, define las variables con `$env:Database__Provider="Sqlite"` y así con las demás.

Cambios al modelo:

```bash
dotnet ef migrations add NombreDelCambio -p src/Sistemas.Core -s src/Sistemas.Web -o Data/Migrations
```

```bash
dotnet ef migrations script -p src/Sistemas.Core -s src/Sistemas.Web -o db/Inicial.sql --idempotent
```

## Instalación en Windows Server (IIS + SQL Server Express)

1. **Base de datos.** En SQL Server Management Studio, ejecuta `db/Inicial.sql` contra una base vacía llamada `Sistemas`. El script es idempotente: sirve también para actualizar.
2. **Publicar:**
   ```bash
   dotnet publish src/Sistemas.Web -c Release -o publish
   ```
   Copia la carpeta `publish` al servidor (p. ej. `C:\inetpub\sistemas`).
3. **IIS.** Crea un sitio que apunte a esa carpeta, con un *Application Pool* propio (p. ej. `Sistemas`) en **"No Managed Code"**. Configura HTTPS con el certificado interno.
4. **Permisos SQL.** Con `Trusted_Connection=True` la aplicación entra como la identidad del pool. En SQL Server crea el login `IIS APPPOOL\Sistemas` y dale `db_datareader` y `db_datawriter` en la base `Sistemas`.
5. **Configuración** en `appsettings.json` del servidor (o variables de entorno del pool):
   - `ConnectionStrings:Sistemas`
   - `Responsiva:Empresa` (nombre de la empresa en las cartas), `Responsiva:Ciudad`, `Responsiva:FirmaAdministracion` (quién firma por la empresa), `Responsiva:DepositoAccesorios` (vacío para omitir el párrafo del depósito)
   - Para el primer arranque: `Inicial:AdminUsuario` y `Inicial:AdminPassword`. Después de entrar y cambiar la contraseña, **quita** `Inicial:AdminPassword`.
6. Entra con el administrador, captura departamentos y tipos de equipo en **Administración → Catálogos** y crea las cuentas del equipo en **Administración → Usuarios**.

SQL Server Express limita cada base a 10 GB. Los escaneos de responsivas se guardan en la base (tabla `Documentos`, máx. 10 MB por archivo); con cartas de algunos cientos de KB alcanza para muchos miles.

## Estado de la iteración 1

Hecho:
- Modelo consolidado (una sola empresa; equipo propio o externo), migración inicial de SQL Server, reglas de entrega/devolución/préstamo/retorno con 32 pruebas.
- Pantallas: inicio (indicadores), equipos, líneas, empleados, departamentos, nueva entrega, devolución, asignaciones activas / préstamos vencidos (con extensión de plazo), responsivas imprimibles (entrega y devolución) con carga del escaneo firmado, catálogos, usuarios.

Pendiente: importador desde FileMaker, Active Directory, fotos, código de barras, exportar a Excel, avisos por correo. Detalle en `docs/01-analisis-filemaker.md`, sección 6.
