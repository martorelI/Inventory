using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Sistemas.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Departamentos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    CreadoEn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModificadoEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Departamentos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Documentos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NombreArchivo = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Contenido = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    SubidoEn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SubidoPor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Documentos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TiposActivo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Categoria = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TiposActivo", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Empleados",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NumeroEmpleado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ApellidoPaterno = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ApellidoMaterno = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Puesto = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DepartamentoId = table.Column<int>(type: "int", nullable: true),
                    CorreoLaboral = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CorreoPersonal = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    CreadoEn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModificadoEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Empleados", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Empleados_Departamentos_DepartamentoId",
                        column: x => x.DepartamentoId,
                        principalTable: "Departamentos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LineasMoviles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Numero = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    Operador = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Iccid = table.Column<string>(type: "nvarchar(22)", maxLength: 22, nullable: true),
                    DepartamentoPropietarioId = table.Column<int>(type: "int", nullable: true),
                    PlanContratado = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RentaMensual = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    NumeroCuenta = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    NumeroContrato = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    FechaContratacion = table.Column<DateOnly>(type: "date", nullable: true),
                    FinPlazoForzoso = table.Column<DateOnly>(type: "date", nullable: true),
                    UltimaRenovacion = table.Column<DateOnly>(type: "date", nullable: true),
                    SoloDatos = table.Column<bool>(type: "bit", nullable: false),
                    Prepago = table.Column<bool>(type: "bit", nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    Notas = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModificadoEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LineasMoviles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LineasMoviles_Departamentos_DepartamentoPropietarioId",
                        column: x => x.DepartamentoPropietarioId,
                        principalTable: "Departamentos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Activos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AssetTag = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Serie = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    TipoActivoId = table.Column<int>(type: "int", nullable: false),
                    Marca = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    Modelo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IdentificadorModelo = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    Especificaciones = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Origen = table.Column<byte>(type: "tinyint", nullable: false),
                    PropietarioExterno = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    NumeroPedimento = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    FechaPedimento = table.Column<DateOnly>(type: "date", nullable: true),
                    NumeroParte = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    FechaLimiteRetorno = table.Column<DateOnly>(type: "date", nullable: true),
                    DepartamentoPropietarioId = table.Column<int>(type: "int", nullable: true),
                    Uso = table.Column<byte>(type: "tinyint", nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    Ubicacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    FechaAdquisicion = table.Column<DateOnly>(type: "date", nullable: true),
                    LoteAdquisicion = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    Valor = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true),
                    PorcentajeDepreciacionAnual = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    AccesoriosOriginales = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Observaciones = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MacAddress = table.Column<string>(type: "nvarchar(17)", maxLength: 17, nullable: true),
                    Imei1 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Imei2 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CuentaDispositivo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    BloqueoOperador = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    NombreEquipo = table.Column<string>(type: "nvarchar(63)", maxLength: 63, nullable: true),
                    DireccionIp = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    Cpu = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RamGb = table.Column<int>(type: "int", nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModificadoEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Activos", x => x.Id);
                    table.CheckConstraint("CK_Activos_ExternoConPropietario", "[Origen] <> 2 OR [PropietarioExterno] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_Activos_Departamentos_DepartamentoPropietarioId",
                        column: x => x.DepartamentoPropietarioId,
                        principalTable: "Departamentos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Activos_TiposActivo_TipoActivoId",
                        column: x => x.TipoActivoId,
                        principalTable: "TiposActivo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Responsivas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Folio = table.Column<int>(type: "int", nullable: false),
                    Tipo = table.Column<byte>(type: "tinyint", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    EmpleadoId = table.Column<int>(type: "int", nullable: true),
                    DepartamentoId = table.Column<int>(type: "int", nullable: true),
                    GeneradaPor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DocumentoFirmadoId = table.Column<int>(type: "int", nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModificadoEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Responsivas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Responsivas_Departamentos_DepartamentoId",
                        column: x => x.DepartamentoId,
                        principalTable: "Departamentos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Responsivas_Documentos_DocumentoFirmadoId",
                        column: x => x.DocumentoFirmadoId,
                        principalTable: "Documentos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Responsivas_Empleados_EmpleadoId",
                        column: x => x.EmpleadoId,
                        principalTable: "Empleados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Bitacora",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ActivoId = table.Column<int>(type: "int", nullable: true),
                    LineaMovilId = table.Column<int>(type: "int", nullable: true),
                    AsignacionId = table.Column<int>(type: "int", nullable: true),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Tipo = table.Column<byte>(type: "tinyint", nullable: false),
                    Detalle = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bitacora", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Bitacora_Activos_ActivoId",
                        column: x => x.ActivoId,
                        principalTable: "Activos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Bitacora_LineasMoviles_LineaMovilId",
                        column: x => x.LineaMovilId,
                        principalTable: "LineasMoviles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Asignaciones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Tipo = table.Column<byte>(type: "tinyint", nullable: false),
                    ActivoId = table.Column<int>(type: "int", nullable: true),
                    LineaMovilId = table.Column<int>(type: "int", nullable: true),
                    EmpleadoId = table.Column<int>(type: "int", nullable: true),
                    DepartamentoId = table.Column<int>(type: "int", nullable: true),
                    ResponsivaEntregaId = table.Column<int>(type: "int", nullable: false),
                    FechaAsignacion = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaCompromiso = table.Column<DateOnly>(type: "date", nullable: true),
                    AccesoriosEntregados = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ObservacionesEntrega = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AsignadoPor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FechaDevolucion = table.Column<DateOnly>(type: "date", nullable: true),
                    ResponsivaDevolucionId = table.Column<int>(type: "int", nullable: true),
                    AccesoriosDevueltos = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CondicionDevolucion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ObservacionesDevolucion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RecibidoPor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModificadoEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Asignaciones", x => x.Id);
                    table.CheckConstraint("CK_Asignaciones_FechaDevolucion", "[FechaDevolucion] IS NULL OR [FechaDevolucion] >= [FechaAsignacion]");
                    table.CheckConstraint("CK_Asignaciones_PrestamoConCompromiso", "[Tipo] <> 2 OR [FechaCompromiso] IS NOT NULL");
                    table.CheckConstraint("CK_Asignaciones_UnArticulo", "([ActivoId] IS NOT NULL AND [LineaMovilId] IS NULL) OR ([ActivoId] IS NULL AND [LineaMovilId] IS NOT NULL)");
                    table.CheckConstraint("CK_Asignaciones_UnPoseedor", "([EmpleadoId] IS NOT NULL AND [DepartamentoId] IS NULL) OR ([EmpleadoId] IS NULL AND [DepartamentoId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_Asignaciones_Activos_ActivoId",
                        column: x => x.ActivoId,
                        principalTable: "Activos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Asignaciones_Departamentos_DepartamentoId",
                        column: x => x.DepartamentoId,
                        principalTable: "Departamentos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Asignaciones_Empleados_EmpleadoId",
                        column: x => x.EmpleadoId,
                        principalTable: "Empleados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Asignaciones_LineasMoviles_LineaMovilId",
                        column: x => x.LineaMovilId,
                        principalTable: "LineasMoviles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Asignaciones_Responsivas_ResponsivaDevolucionId",
                        column: x => x.ResponsivaDevolucionId,
                        principalTable: "Responsivas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Asignaciones_Responsivas_ResponsivaEntregaId",
                        column: x => x.ResponsivaEntregaId,
                        principalTable: "Responsivas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "TiposActivo",
                columns: new[] { "Id", "Activo", "Categoria", "Nombre" },
                values: new object[,]
                {
                    { 1, true, 1, "Celular" },
                    { 2, true, 1, "Tablet" },
                    { 3, true, 1, "GPS" },
                    { 10, true, 2, "Laptop" },
                    { 11, true, 2, "Computadora" },
                    { 12, true, 2, "Servidor" },
                    { 20, true, 3, "Monitor" },
                    { 21, true, 3, "Teclado" },
                    { 22, true, 3, "Mouse" },
                    { 23, true, 3, "Cámara" },
                    { 24, true, 3, "Micrófono" },
                    { 25, true, 3, "Tablet de dibujo" },
                    { 26, true, 3, "Escáner de códigos" },
                    { 27, true, 3, "Impresora de etiquetas" },
                    { 40, true, 9, "Teléfono fijo" },
                    { 41, true, 9, "Televisión" },
                    { 42, true, 9, "Audio/Video" },
                    { 43, true, 9, "Equipo de redes" },
                    { 44, true, 9, "Checador" },
                    { 45, true, 9, "Radio" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Activos_AssetTag",
                table: "Activos",
                column: "AssetTag",
                unique: true,
                filter: "[AssetTag] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Activos_DepartamentoPropietarioId",
                table: "Activos",
                column: "DepartamentoPropietarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Activos_Imei1",
                table: "Activos",
                column: "Imei1");

            migrationBuilder.CreateIndex(
                name: "IX_Activos_NumeroPedimento",
                table: "Activos",
                column: "NumeroPedimento");

            migrationBuilder.CreateIndex(
                name: "IX_Activos_Serie",
                table: "Activos",
                column: "Serie",
                unique: true,
                filter: "[Serie] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Activos_TipoActivoId",
                table: "Activos",
                column: "TipoActivoId");

            migrationBuilder.CreateIndex(
                name: "IX_Asignaciones_Activo_Historial",
                table: "Asignaciones",
                columns: new[] { "ActivoId", "FechaAsignacion" });

            migrationBuilder.CreateIndex(
                name: "IX_Asignaciones_DepartamentoId_FechaDevolucion",
                table: "Asignaciones",
                columns: new[] { "DepartamentoId", "FechaDevolucion" });

            migrationBuilder.CreateIndex(
                name: "IX_Asignaciones_EmpleadoId_FechaDevolucion",
                table: "Asignaciones",
                columns: new[] { "EmpleadoId", "FechaDevolucion" });

            migrationBuilder.CreateIndex(
                name: "IX_Asignaciones_Linea_Historial",
                table: "Asignaciones",
                columns: new[] { "LineaMovilId", "FechaAsignacion" });

            migrationBuilder.CreateIndex(
                name: "IX_Asignaciones_ResponsivaDevolucionId",
                table: "Asignaciones",
                column: "ResponsivaDevolucionId");

            migrationBuilder.CreateIndex(
                name: "IX_Asignaciones_ResponsivaEntregaId",
                table: "Asignaciones",
                column: "ResponsivaEntregaId");

            migrationBuilder.CreateIndex(
                name: "UX_Asignaciones_Activo_Activa",
                table: "Asignaciones",
                column: "ActivoId",
                unique: true,
                filter: "[ActivoId] IS NOT NULL AND [FechaDevolucion] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Asignaciones_Linea_Activa",
                table: "Asignaciones",
                column: "LineaMovilId",
                unique: true,
                filter: "[LineaMovilId] IS NOT NULL AND [FechaDevolucion] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Bitacora_ActivoId_Fecha",
                table: "Bitacora",
                columns: new[] { "ActivoId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_Bitacora_LineaMovilId_Fecha",
                table: "Bitacora",
                columns: new[] { "LineaMovilId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_Departamentos_Nombre",
                table: "Departamentos",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Empleados_DepartamentoId",
                table: "Empleados",
                column: "DepartamentoId");

            migrationBuilder.CreateIndex(
                name: "IX_Empleados_NumeroEmpleado",
                table: "Empleados",
                column: "NumeroEmpleado",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LineasMoviles_DepartamentoPropietarioId",
                table: "LineasMoviles",
                column: "DepartamentoPropietarioId");

            migrationBuilder.CreateIndex(
                name: "IX_LineasMoviles_Numero",
                table: "LineasMoviles",
                column: "Numero",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Responsivas_DepartamentoId",
                table: "Responsivas",
                column: "DepartamentoId");

            migrationBuilder.CreateIndex(
                name: "IX_Responsivas_DocumentoFirmadoId",
                table: "Responsivas",
                column: "DocumentoFirmadoId");

            migrationBuilder.CreateIndex(
                name: "IX_Responsivas_EmpleadoId",
                table: "Responsivas",
                column: "EmpleadoId");

            migrationBuilder.CreateIndex(
                name: "IX_Responsivas_Folio",
                table: "Responsivas",
                column: "Folio",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TiposActivo_Nombre",
                table: "TiposActivo",
                column: "Nombre",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Asignaciones");

            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "Bitacora");

            migrationBuilder.DropTable(
                name: "Responsivas");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "Activos");

            migrationBuilder.DropTable(
                name: "LineasMoviles");

            migrationBuilder.DropTable(
                name: "Documentos");

            migrationBuilder.DropTable(
                name: "Empleados");

            migrationBuilder.DropTable(
                name: "TiposActivo");

            migrationBuilder.DropTable(
                name: "Departamentos");
        }
    }
}
