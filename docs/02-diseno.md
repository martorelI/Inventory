# Diseño: control de asignaciones (iteración 1)

## Modelo

```mermaid
erDiagram
    Departamento ||--o{ Empleado : ""
    TipoActivo ||--o{ Activo : clasifica
    Departamento |o--o{ Activo : "es dueño de"
    Departamento |o--o{ LineaMovil : "paga"
    Activo ||--o{ Asignacion : historial
    LineaMovil ||--o{ Asignacion : historial
    Empleado |o--o{ Asignacion : "tiene / tuvo"
    Departamento |o--o{ Asignacion : "tiene / tuvo"
    Responsiva ||--|{ Asignacion : "entrega (folio)"
    Responsiva |o--o{ Asignacion : "devolución (folio)"
    Responsiva |o--o| Documento : "escaneo firmado"
    Activo ||--o{ EventoBitacora : ""
    LineaMovil ||--o{ EventoBitacora : ""
```

| Tabla | Qué es |
|---|---|
| `Activos` | Todo equipo físico: celulares, tablets, laptops, PCs, monitores… Los campos de móvil (IMEI, cuenta) y de cómputo (nombre de equipo, IP, CPU, RAM) son opcionales; la pantalla muestra los que aplican según la categoría del tipo. Si el equipo es **externo**, guarda también su dueño y los datos del pedimento |
| `LineasMoviles` | Números celulares. Se asignan aparte del teléfono |
| `Asignaciones` | **Un artículo** (un activo **o** una línea) en manos de **un poseedor** (un empleado **o** un departamento) durante un periodo. Activa = sin `FechaDevolucion` |
| `Responsivas` | La carta. Agrupa lo que se entregó junto (o se devolvió junto) y lleva el **folio consecutivo**. Entregas y devoluciones comparten la secuencia de folios |
| `Bitacora` | Eventos por activo o línea: alta, cambios de campos clave, asignación, devolución, baja, notas e incidencias |

### Origen, propiedad, propósito y posesión

El sistema maneja **una sola empresa** (la local, configurada en `Responsiva:Empresa`). Son cuatro preguntas distintas y cada una tiene su campo:

| Pregunta | Campo | Valores |
|---|---|---|
| ¿Es de la empresa o de otra? | `Activo.Origen` | **Propio**, o **Externo**: propiedad de otra empresa, ingresado por importación temporal. Lleva `PropietarioExterno`, `NumeroPedimento` (15 dígitos), `FechaPedimento`, `NumeroParte` y, si hay plazo, `FechaLimiteRetorno` |
| ¿A qué departamento pertenece? | `Activo.DepartamentoPropietarioId` | Un departamento, o vacío = Sistemas (pool general). En un externo, el área que lo recibió |
| ¿Para qué existe? | `Activo.Uso` | **Asignación / resguardo**: se entrega sin fecha de regreso. **Préstamo temporal**: pertenece al pool de préstamo |
| ¿Quién lo tiene ahora? | `Asignacion` activa | Un empleado o un departamento, con `Tipo` = Resguardo o Préstamo |

Ejemplos:
- Celular del gerente de ventas: propiedad de *Ventas*, uso *Asignación*, en resguardo de *Juan Pérez*.
- PC de recepción: propiedad de *Recepción*, uso *Asignación*, en resguardo del *departamento Recepción* (no de una persona).
- Laptop para juntas o viajes: propiedad de *Sistemas*, uso *Préstamo*, prestada a *Ana López* hasta el viernes.
- Laptop que envió un cliente para su proyecto: origen *Externo* (dueño *Cliente USA Inc.*, pedimento 26 40 3456 6001234), pertenece a *Ingeniería*, en resguardo de *Luis Pérez*. Al terminar el proyecto se devuelve y se marca **Retornado**.

## Reglas de negocio

Están en `src/Sistemas.Core/Services/AsignacionService.cs`. Cada una tiene una prueba en `tests/Sistemas.Tests`.

**Entrega**
- Exactamente un poseedor: empleado activo **o** departamento activo.
- Al menos un artículo; sin repetidos.
- El equipo debe estar en **Alta** y **sin asignación activa**. La línea debe estar **Activa** y sin asignación activa.
- Un equipo de **uso Préstamo** solo sale como préstamo. Un equipo de uso Asignación puede salir en resguardo o en préstamo.
- Un **préstamo** requiere `FechaCompromiso` ≥ fecha de entrega.
- La fecha de entrega no puede ser futura (sí puede ser pasada, para capturar entregas atrasadas).
- Se genera la responsiva (folio = máximo + 1) y un evento de bitácora por artículo. `AsignadoPor` es el usuario en sesión.
- **Candado en la base de datos**: los índices únicos filtrados `UX_Asignaciones_Activo_Activa` y `UX_Asignaciones_Linea_Activa` impiden dos asignaciones activas del mismo artículo, aunque dos personas guarden al mismo tiempo. Además hay `CHECK`s: un artículo, un poseedor, préstamo con fecha, devolución ≥ entrega.

**Devolución**
- Solo asignaciones activas, todas del **mismo poseedor** (una carta de devolución).
- Fecha ≥ fecha de entrega de cada artículo y no futura.
- Si no se indican accesorios devueltos, se asume que regresaron los mismos que se entregaron (igual que EditarDevolucion en FileMaker).
- Se puede devolver una parte: por ejemplo, el teléfono sí y la línea no.
- Si un préstamo regresa tarde, la bitácora anota los días de retraso.

**Equipos**
- Asset tag en mayúsculas, sin espacios; asset tag y serie únicos. IMEI de 15 dígitos.
- No se puede cambiar el *uso* ni dar de baja / mandar a reparación un equipo que está entregado.
- Un equipo dado de baja no se reactiva desde la aplicación.
- **Externos**: requieren la empresa dueña; el pedimento, si se captura, debe tener 15 dígitos. Se asignan y prestan igual que los propios. Solo un externo puede pasar a **Retornado** (regresó a su dueño), y solo si no está entregado; un retornado ya no puede entregarse. El tablero muestra cuántos externos siguen en planta y cuántos deben retornarse en los próximos 30 días. Un equipo propio no guarda datos de importación.
- Cambios en asset tag, serie, IMEI, tipo, ubicación, origen, propietario externo, pedimento, fecha límite de retorno, departamento, uso, nombre de equipo y valor quedan en la bitácora con valor anterior y nuevo.

## Arquitectura

```
src/Sistemas.Core     Dominio, EF Core (DbContext + migraciones), servicios con las reglas
src/Sistemas.Web      ASP.NET Core Razor Pages (Bootstrap 5), autenticación, pantallas
tests/Sistemas.Tests  xUnit sobre SQLite en memoria (mismos índices y CHECKs)
```

- **.NET 10 (LTS)**, **EF Core 10**, **SQLite** (un archivo; sin servidor de base de datos).
- Linux + nginx como proxy inverso con HTTPS; la app corre como servicio de systemd en `127.0.0.1` (ver `03-despliegue-linux.md`).
- Razor Pages: páginas renderizadas en servidor, sin SPA. Es lo más simple de operar y lo más parecido al flujo de layouts de FileMaker.
- **Independiente de la base de datos**: la búsqueda usa un campo `TextoBusqueda` precalculado (minúsculas, sin acentos) en lugar de funciones propias de SQLite. Para pasar a PostgreSQL basta cambiar el proveedor, regenerar la migración y copiar los datos.
- **Zona horaria propia** (`ZonaHoraria`, por omisión `America/Tijuana`): "hoy", los préstamos vencidos y la bitácora no dependen de la zona del servidor.
- SQLite en modo WAL: las lecturas no esperan a las escrituras; las escrituras se hacen una a la vez, lo cual sobra para un equipo de pocas personas.
- Las reglas viven en `Sistemas.Core` y no dependen de la web: el futuro importador o una API pueden reutilizarlas.
- `IUsuarioActual` aísla "quién está operando". Cambiar a Active Directory no toca los servicios.

## Autenticación

**Ahora:** cuentas locales con ASP.NET Core Identity (tablas `AspNet*` en la misma base). Las llaves que firman la cookie de sesión se guardan en la carpeta de datos, así que reiniciar o actualizar la app no cierra las sesiones. Pantallas propias en español: inicio de sesión, cambio de contraseña y administración de usuarios (solo rol *Admin*). No hay registro público. Bloqueo tras 5 intentos fallidos. El primer administrador se crea al arrancar si no hay usuarios y existen `Inicial:AdminUsuario` / `Inicial:AdminPassword` en la configuración.

**Después: entrar con la cuenta de la empresa.** El esquema de Windows (Kerberos, inicio de sesión transparente) no aplica en un VPS, porque requiere que el servidor esté unido al dominio y en la red de la empresa. Opciones:
1. **Microsoft Entra ID** (si la empresa tiene Microsoft 365): OpenID Connect; se entra con la cuenta de Microsoft de la empresa y el rol *Admin* sale de un grupo. Es lo más limpio para una app expuesta a internet.
2. **LDAP contra el Active Directory local**, a través de una VPN o túnel del VPS a la red de la planta. Más frágil y exige exponer el controlador de dominio al túnel.
3. Seguir con cuentas locales y agregar **autenticación en dos pasos** (Identity ya la soporta; faltan las pantallas).

En cualquier caso `IUsuarioActual` aísla el nombre del usuario, así que los servicios no cambian y los registros históricos se conservan. El enlace `Empleado.NumeroEmpleado` ↔ atributo `employeeID` sigue sirviendo para sincronizar empleados.

## Contraseñas de dispositivos y cuentas

FileMaker guarda contraseñas en texto plano (`PasswordCuenta`, `Credenciales`, `CorreosDeLaEmpresa`). En esta versión **no se guardan**. Recomendación: un gestor de contraseñas para el equipo de Sistemas (Bitwarden/Vaultwarden autohospedado o KeePass en un recurso compartido). Si se requiere dentro de la aplicación, se puede agregar en otra iteración, cifrado con ASP.NET Core Data Protection, con permiso aparte y registro de quién la consultó.

## Pendiente para próximas iteraciones
Ver la sección 6 de `01-analisis-filemaker.md`.
