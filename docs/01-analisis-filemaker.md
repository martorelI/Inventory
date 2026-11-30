# Análisis del mecanismo de asignación en FileMaker

Fuente: `sistemas.fmp12` exportado con *Save a Copy as XML* (FileMaker 21.1.3). El archivo tiene 37 tablas, 24 relaciones, 70 scripts y 61 layouts. Este análisis cubre solo lo relacionado con equipos, líneas y asignaciones. Tóner, impresoras, bordadoras, CCTV y bitácora de actividades quedan para iteraciones posteriores.

## 1. Tablas que intervienen

| Tabla FileMaker | Qué guarda | Notas |
|---|---|---|
| `EquiposMoviles` | Celulares, tablets, GPS… y también laptops y computadoras (lista `TipoEquipoMovil`) | IMEI1/2, AssetID (único), valor, % de depreciación, cuenta y **contraseña** del dispositivo |
| `LineasMoviles` | Números celulares | Operador, ICCID, plan, renta, fin de plazo forzoso, solo datos, prepago |
| `AsignacionesEquiposMoviles` | Tabla puente: **una fila = una entrega** | `_FK_EquiposMoviles`, `_FK_LineasMoviles`, `_FK_Empleados`, `EstadoAsignacion` (Activo/Inactivo), fechas, accesorios, quién entregó/recibió, `FolioAsignacion` (serial), `CartaResponsiva` (contenedor) |
| `Empleados` | Personas | `NumeroEmpleado` único; **Empresa y Departamento son texto libre** |
| `AnotacionesEquiposMoviles` / `AnotacionesLineasMoviles` | Bitácora por equipo / línea | Fecha, detalle, usuario |
| `Inventario` | Equipo de cómputo y periféricos | AssetTag único, nombre de equipo, IP, MAC, CPU, RAM, **Departamento / Ubicación / Propietario como texto** |
| `Inventario_RegistroDeCambios` | Cambios de ubicación, serie y asset tag | Lo llenan los scripts `ControlDeCambios_*` |
| `Inventario_ImportExport` | Pedimentos de importación | Se relaciona con `Inventario` por `Serie` |
| `Telefonos` (v1) | Versión anterior, plana: el usuario vive dentro del registro del teléfono | "Usuarios anteriores" es un campo de texto; sin historial real |

Relaciones relevantes:

```
AsignacionesEquiposMoviles::_FK_Empleados      = Empleados::PrimaryKey
AsignacionesEquiposMoviles::_FK_EquiposMoviles = EquiposMoviles::PrimaryKey
AsignacionesEquiposMoviles::_FK_LineasMoviles  = LineasMoviles::PrimaryKey
LineasMoviles||Asignadas|| ↔ Asignaciones      PrimaryKey = _FK_LineasMoviles AND ||1|| = Asignado_Flag
EquiposMoviles::Empresa = Empresas::Nombre      (por texto)
LineasMoviles::Empresa  = Empresas::Nombre      (por texto)
Inventario → Inventario_RegistroDeCambios       (sin relación con Asignaciones)
```

## 2. Cómo funciona hoy

### Entrega
1. En el layout `AsignacionesEquiposMoviles` se abre un popover. El script **EditarAsignacion** llena `FechaAsignacion = hoy` y `UsuarioAsignador = Get(userName)` si están vacíos.
2. El usuario elige de tres listas que muestran **texto**: equipo (`Serie - Marca Modelo`), empleado (`Apellidos - NumEmpleado`) y línea (`Número - Operador`).
3. **AceptarAsignacion** valida que haya empleado, asignador y (equipo **o** línea), pide confirmación y luego obtiene las llaves con `VLookup` sobre ese texto:
   ```
   _FK_EquiposMoviles = VLookup(EquiposMoviles::EquipoMovil_Asignacion; EquipoMovil_Asignacion; "PrimaryKey")
   ```
   Finalmente pone `EstadoAsignacion = "Activo"`.

### Asignación activa de un equipo / línea
No hay relación filtrada; se calcula con un truco de concatenación:
```
_FK_AsignacionActiva = VLookup(AsignacionesEquiposMoviles::_VLookup_Match_EquiposMoviles;  PrimaryKey & "Activo"; ...PrimaryKey)
_VLookup_Match_EquiposMoviles = _FK_EquiposMoviles & EstadoAsignacion
```
De ahí salen `Usuario_AsignacionActiva`, `LineaMovil_AsignacionActiva`, `FechaAsignacion_AsignacionActiva` y `Asignado_Flag`, también por `VLookup`.

### Devolución
1. **EditarDevolucion** llena fecha = hoy, `AccesoriosDevolucion = AccesoriosAsignacion` y `UsuarioDevolucion = Get(userName)`.
2. **AceptarDevolucion** valida que la fecha de devolución sea ≥ la de asignación y que haya fecha y usuario; pone `EstadoAsignacion = "Inactivo"`.

### Documentos y reportes
- Layouts `ResponsivaEquiposMoviles` y `CartaDevolucionAsignacionMovil` (la carta lleva ciudad y firmante fijos en el layout). El escaneo firmado se guarda en el contenedor `CartaResponsiva`.
- Reportes: `ReporteTodosLosEquiposAsignadosMD` (activos + empresa "MD" − líneas solo datos + tipo Celular), `ReporteLineasLibres`, `ReporteLineasVencidas` (operador "AT&T" y `FinPlazoFijo < hoy`), `ReporteLineasMD`, `ReporteLineasExceptoShaz`.
- El historial se ve en un portal del layout `EquiposMoviles` ("HISTORIAL DE ASIGNACIONES pasadas").

### Lo que funciona bien y se conserva
- La tabla puente: **cada entrega es un registro nuevo**, nunca se sobrescribe, así que el historial existe.
- Folio consecutivo, accesorios entregados vs. devueltos, valores por defecto al devolver.
- Carta responsiva + escaneo firmado.
- Bitácora de anotaciones por equipo y por línea.
- Valor del equipo y % de depreciación (la carta usa la valuación).

## 3. Problemas encontrados

| # | Problema | Dónde | Consecuencia | En la versión .NET |
|---|---|---|---|---|
| 1 | **Nada impide asignar algo que ya está asignado.** Las listas muestran todos los equipos y líneas, y AceptarAsignacion no revisa | VL `EquiposMoviles_Asignacion`, `LineasMoviles_Asignacion`; script AceptarAsignacion | Pueden existir dos asignaciones "Activo" del mismo equipo. `VLookup` devuelve solo la primera, así que la otra queda invisible | Validación en el servicio **y** índice único filtrado en SQL Server (`UX_Asignaciones_Activo_Activa`, `UX_Asignaciones_Linea_Activa`). La pantalla de entrega solo ofrece lo disponible |
| 2 | **Las llaves se obtienen del texto mostrado** con `VLookup` | AceptarAsignacion | Si dos equipos tienen la misma serie/marca/modelo, o dos empleados el mismo nombre sin número, se liga el registro equivocado. Si se cambia la lista después de aceptar, la llave queda desactualizada | Se selecciona por Id |
| 3 | Una asignación **mezcla equipo y línea** en un solo registro | `AsignacionesEquiposMoviles` | No se puede devolver el teléfono y conservar la línea (o cambiar de teléfono) sin cerrar toda la asignación | Un renglón por artículo; la *responsiva* agrupa lo que se entregó junto |
| 4 | Solo se entrega a **empleados**; no hay dueño, préstamo ni fecha de regreso | Modelo | No se distingue el equipo de un departamento del equipo para préstamo; no hay forma de saber qué préstamo está vencido | `DepartamentoPropietario`, `Uso` (Asignación / Préstamo), `Tipo` de asignación, `FechaCompromiso`, entrega a departamento |
| 5 | **Cómputo no tiene asignaciones.** El layout `Inventario` tiene una sección "Préstamo del equipo" con campos de `EquiposMoviles` y `AsignacionesEquiposMoviles`, pero `Inventario` no tiene relación con esas tablas | Layout `Inventario` | La sección muestra datos que no corresponden al equipo (o nada) | Misma tabla y mismo mecanismo para todo |
| 6 | **Laptops y computadoras pueden existir en dos tablas** (`EquiposMoviles` con tipo Laptop/Computadora e `Inventario`) | Lista `TipoEquipoMovil` | Duplicados y conteos incorrectos | Una sola tabla `Activos`; la migración deduplica por serie / asset tag |
| 7 | El estado es texto editable ("Activo"/"Inactivo"); `Asignado_Flag` es Text en un lado y Number en otro | `EstadoAsignacion` | Se puede "reactivar" una asignación a mano | La asignación está activa si no tiene `FechaDevolucion`; no hay campo de estado que editar |
| 8 | AceptarDevolucion compara fechas antes de revisar si están vacías; no revisa fechas futuras | Script | Mensaje confuso ("la fecha no coincide") cuando falta la fecha | Validaciones completas con mensajes claros |
| 9 | **Contraseñas en texto plano** | `EquiposMoviles::PasswordCuenta`, `CorreosDeLaEmpresa::Contraseña`, `Credenciales::Contraseña` | Cualquiera con acceso al archivo las ve | No se migran a la app (ver `02-diseno.md`) |
| 10 | Empresa ligada por **nombre**; reportes con valores fijos ("MD", "shaz", "AT&T") | Relaciones y scripts de reportes | Renombrar una empresa rompe la relación; los reportes no sirven para otra empresa u operador | Ya no hay varias empresas: la empresa local se configura una vez y el equipo de otra empresa se marca como **externo** (importación temporal). Los reportes son filtros |
| 14 | El pedimento vive en otra tabla (`Inventario_ImportExport`) ligada **por serie**, y solo para cómputo | Relación `Inventario_ImportExport::Serie = Inventario::Serie` | Si la serie se captura distinto no aparece el pedimento; los móviles no tienen dónde registrarlo | El pedimento, la fecha, el número de parte y el dueño externo son campos del propio equipo, para cualquier tipo |
| 11 | IMEI, ICCID y número celular guardados como **Number** | Campos | En SQL se perderían ceros a la izquierda o precisión (ICCID tiene 19-20 dígitos) | Texto, solo dígitos, validados |
| 12 | El control de cambios del inventario depende de *triggers* del layout (`$$ONOBJECTENTER_Value`) | `ControlDeCambios_*` | Si el dato se cambia desde otro layout, importación o FileMaker Go, no queda registro | La bitácora se escribe en el servicio, siempre |
| 13 | Firmante y ciudad fijos en el layout de la carta | `ResponsivaEquiposMoviles` | Hay que editar el layout si cambia el responsable | Configuración (`appsettings.json`, sección `Responsiva`) |

## 4. Mapeo de campos

### EquiposMoviles → `Activos`
| FileMaker | .NET | Nota |
|---|---|---|
| AssetID | AssetTag | Mayúsculas, único |
| Serie, Marca, Modelo, Identificador de modelo, Especificaciones | igual | |
| Tipo | TipoActivoId | Catálogo `TiposActivo` |
| IMEI1, IMEI2 | Imei1, Imei2 | Texto de 15 dígitos |
| Direccion MAC | MacAddress | |
| CuentaDispositivo | CuentaDispositivo | |
| PasswordCuenta | — | No se migra |
| BloqueoIMEI | BloqueoOperador | |
| Empresa (texto) | — | Ya no se maneja por empresa. Ver pregunta 7 |
| Ubicacion | Ubicacion | |
| EstadoDelActivo (Alta/Baja) | Estado | Alta / En reparación / Baja |
| Fecha de adquisicion, Lote de Adquisicion | FechaAdquisicion, LoteAdquisicion | |
| Valor del equipo, Porcentaje de depreciacion anual | Valor, PorcentajeDepreciacionAnual | "Valor calculado actual" se calcula |
| AccesoriosOriginales, Observaciones | igual | |
| Imagen, FotoEstadoActualAnverso/Reverso | — | Iteración posterior (fotos) |
| CorreoLaboral | — | Pertenece al empleado |
| — | DepartamentoPropietarioId, Uso | **Nuevos.** Hay que definirlos al migrar (por defecto: Sistemas / Asignación) |

### Inventario → `Activos`
| FileMaker | .NET | Nota |
|---|---|---|
| AssetTag, Serie, Marca, Modelo, Tipo | AssetTag, Serie, Marca, Modelo, TipoActivoId | |
| NombreEquipo, IP, MACAddress, CPU, RAM | NombreEquipo, DireccionIp, MacAddress, Cpu, RamGb | |
| Departamento | DepartamentoPropietarioId | **Por confirmar**, ver preguntas |
| Ubicacion | Ubicacion | La lista `DepartamentosComputadoras` sale de este campo |
| Propietario | — | **Por confirmar**, ver preguntas |
| EstadoDelActivo, Fecha de adquisicion, Valuacion del equipo, Observaciones | Estado, FechaAdquisicion, Valor, Observaciones | |
| Inventario_RegistroDeCambios | `Bitacora` (Tipo = Cambio) | |
| Inventario_ImportExport: No Pedimento, Fecha Pedimento, Num Parte | NumeroPedimento, FechaPedimento, NumeroParte | Se ligan por serie durante la migración; el equipo queda como **Externo** (ver pregunta 8) |

### LineasMoviles → `LineasMoviles`
Número, Operador, ICCID, Plan contratado, RentaDePlan, NumeroDeCuenta, NumeroDeContrato, Fecha de contratacion, **FinPlazoFijo → FinPlazoForzoso**, UltimaRenovacion, Solo Datos Moviles (Si/No → bool), Prepago (→ bool), Notas + Observaciones → Notas. `Radio` no se migra (por confirmar). `Empresa` no se migra. Se agrega `DepartamentoPropietarioId` (quién paga).

### AsignacionesEquiposMoviles → `Responsivas` + `Asignaciones`
Cada registro de FileMaker genera **una responsiva de entrega** (folio = `FolioAsignacion`) y **uno o dos renglones** en `Asignaciones` (uno para el equipo, otro para la línea). Si `EstadoAsignacion = "Inactivo"`, se genera también la responsiva de devolución con `FechaDevolucion`, `AccesoriosDevolucion`, `ObservacionesDevolucion` y `UsuarioDevolucion`. Todas se migran como **Resguardo** (en FileMaker no había préstamos). El contenedor `CartaResponsiva` → `Documentos`.

Antes de migrar hay que revisar los casos del problema #1: equipos o líneas con más de una asignación "Activo". El importador los listará para decidir cuál es la buena.

## 5. Preguntas para ti

1. **`Inventario::Departamento` y `Inventario::Propietario`**: ¿qué significa cada uno hoy? Propuse que `Departamento` sea el **departamento dueño** y `Ubicacion` la ubicación física. `Propietario` no aparece en el layout `Inventario`. ¿Se usa?
2. ¿Los **periféricos** (monitor, teclado, mouse…) también se entregan con responsiva o solo se inventarían? El modelo permite ambas cosas; la pregunta es si se migran al mismo tiempo.
3. La tabla **`Telefonos` (v1)** y su campo "Usuarios anteriores": ¿migramos ese texto como anotaciones de bitácora o se descarta?
4. Para el **pool de préstamo**: ¿qué plazo por defecto quieres? Puse 7 días cuando se presta un equipo del pool. ¿Quién puede prestar: cualquier usuario del sistema o solo Sistemas?
5. ¿Un **equipo de un departamento** puede prestarse temporalmente a otra persona? Hoy el sistema lo permite (préstamo con fecha compromiso), siempre que el equipo no esté marcado como de préstamo exclusivo.
6. **`LineasMoviles::Radio`**: ¿es el ID de radio Nextel/PTT? ¿Sigue vigente?
7. En FileMaker el campo **Empresa** de equipos y líneas tiene valores como "MD" y "Shaz". Ahora hay una sola empresa local. ¿Los equipos de las otras empresas se migran como **externos** (con esa empresa como dueña), o eran empresas hermanas que se consideran propias?
8. ¿Hay equipo **propio** importado temporalmente (activo fijo con pedimento a nombre de la empresa)? Hoy los datos del pedimento solo se capturan en equipo externo. Si también aplica a equipo propio, se habilitan para ambos.

## 6. Siguientes iteraciones propuestas

1. **Importador FileMaker → SQL Server** (exportación a CSV/Excel desde FileMaker) con reporte de duplicados y asignaciones dobles.
2. **Active Directory**: Windows Authentication en IIS y roles por grupos de AD; enlace `Empleado.NumeroEmpleado` ↔ atributo `employeeID`.
3. Fotos del equipo (estado actual anverso/reverso) y adjuntos.
4. Búsqueda por **código de barras** desde el celular (reemplazo de `BuscarEquipoPorAssetTag` en FileMaker Go).
5. Reportes exportables a Excel y aviso por correo de préstamos vencidos y fin de plazo de líneas.
6. Resto de módulos: tóner e impresoras, bitácora de actividades, CCTV, bordadoras, correos.
