IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] nvarchar(450) NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] nvarchar(450) NOT NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE TABLE [Departamentos] (
        [Id] int NOT NULL IDENTITY,
        [Nombre] nvarchar(100) NOT NULL,
        [Activo] bit NOT NULL,
        [CreadoEn] datetime2 NOT NULL,
        [CreadoPor] nvarchar(100) NOT NULL,
        [ModificadoEn] datetime2 NULL,
        [ModificadoPor] nvarchar(100) NULL,
        CONSTRAINT [PK_Departamentos] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE TABLE [Documentos] (
        [Id] int NOT NULL IDENTITY,
        [NombreArchivo] nvarchar(260) NOT NULL,
        [ContentType] nvarchar(100) NOT NULL,
        [Contenido] varbinary(max) NOT NULL,
        [SubidoEn] datetime2 NOT NULL,
        [SubidoPor] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Documentos] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE TABLE [TiposActivo] (
        [Id] int NOT NULL IDENTITY,
        [Nombre] nvarchar(60) NOT NULL,
        [Categoria] int NOT NULL,
        [Activo] bit NOT NULL,
        CONSTRAINT [PK_TiposActivo] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] nvarchar(450) NOT NULL,
        [RoleId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] nvarchar(450) NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE TABLE [Empleados] (
        [Id] int NOT NULL IDENTITY,
        [NumeroEmpleado] nvarchar(20) NOT NULL,
        [Nombre] nvarchar(100) NOT NULL,
        [ApellidoPaterno] nvarchar(100) NOT NULL,
        [ApellidoMaterno] nvarchar(100) NULL,
        [Puesto] nvarchar(100) NULL,
        [DepartamentoId] int NULL,
        [CorreoLaboral] nvarchar(200) NULL,
        [CorreoPersonal] nvarchar(200) NULL,
        [Activo] bit NOT NULL,
        [CreadoEn] datetime2 NOT NULL,
        [CreadoPor] nvarchar(100) NOT NULL,
        [ModificadoEn] datetime2 NULL,
        [ModificadoPor] nvarchar(100) NULL,
        CONSTRAINT [PK_Empleados] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Empleados_Departamentos_DepartamentoId] FOREIGN KEY ([DepartamentoId]) REFERENCES [Departamentos] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE TABLE [LineasMoviles] (
        [Id] int NOT NULL IDENTITY,
        [Numero] nvarchar(15) NOT NULL,
        [Operador] nvarchar(40) NOT NULL,
        [Iccid] nvarchar(22) NULL,
        [DepartamentoPropietarioId] int NULL,
        [PlanContratado] nvarchar(100) NULL,
        [RentaMensual] decimal(10,2) NULL,
        [NumeroCuenta] nvarchar(40) NULL,
        [NumeroContrato] nvarchar(40) NULL,
        [FechaContratacion] date NULL,
        [FinPlazoForzoso] date NULL,
        [UltimaRenovacion] date NULL,
        [SoloDatos] bit NOT NULL,
        [Prepago] bit NOT NULL,
        [Estado] tinyint NOT NULL,
        [Notas] nvarchar(max) NULL,
        [CreadoEn] datetime2 NOT NULL,
        [CreadoPor] nvarchar(100) NOT NULL,
        [ModificadoEn] datetime2 NULL,
        [ModificadoPor] nvarchar(100) NULL,
        CONSTRAINT [PK_LineasMoviles] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_LineasMoviles_Departamentos_DepartamentoPropietarioId] FOREIGN KEY ([DepartamentoPropietarioId]) REFERENCES [Departamentos] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE TABLE [Activos] (
        [Id] int NOT NULL IDENTITY,
        [AssetTag] nvarchar(30) NULL,
        [Serie] nvarchar(60) NULL,
        [TipoActivoId] int NOT NULL,
        [Marca] nvarchar(60) NULL,
        [Modelo] nvarchar(100) NULL,
        [IdentificadorModelo] nvarchar(60) NULL,
        [Especificaciones] nvarchar(500) NULL,
        [Origen] tinyint NOT NULL,
        [PropietarioExterno] nvarchar(150) NULL,
        [NumeroPedimento] nvarchar(15) NULL,
        [FechaPedimento] date NULL,
        [NumeroParte] nvarchar(60) NULL,
        [FechaLimiteRetorno] date NULL,
        [DepartamentoPropietarioId] int NULL,
        [Uso] tinyint NOT NULL,
        [Estado] tinyint NOT NULL,
        [Ubicacion] nvarchar(100) NULL,
        [FechaAdquisicion] date NULL,
        [LoteAdquisicion] nvarchar(60) NULL,
        [Valor] decimal(12,2) NULL,
        [PorcentajeDepreciacionAnual] decimal(5,2) NULL,
        [AccesoriosOriginales] nvarchar(500) NULL,
        [Observaciones] nvarchar(max) NULL,
        [MacAddress] nvarchar(17) NULL,
        [Imei1] nvarchar(20) NULL,
        [Imei2] nvarchar(20) NULL,
        [CuentaDispositivo] nvarchar(200) NULL,
        [BloqueoOperador] nvarchar(60) NULL,
        [NombreEquipo] nvarchar(63) NULL,
        [DireccionIp] nvarchar(45) NULL,
        [Cpu] nvarchar(100) NULL,
        [RamGb] int NULL,
        [CreadoEn] datetime2 NOT NULL,
        [CreadoPor] nvarchar(100) NOT NULL,
        [ModificadoEn] datetime2 NULL,
        [ModificadoPor] nvarchar(100) NULL,
        CONSTRAINT [PK_Activos] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Activos_ExternoConPropietario] CHECK ([Origen] <> 2 OR [PropietarioExterno] IS NOT NULL),
        CONSTRAINT [FK_Activos_Departamentos_DepartamentoPropietarioId] FOREIGN KEY ([DepartamentoPropietarioId]) REFERENCES [Departamentos] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Activos_TiposActivo_TipoActivoId] FOREIGN KEY ([TipoActivoId]) REFERENCES [TiposActivo] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE TABLE [Responsivas] (
        [Id] int NOT NULL IDENTITY,
        [Folio] int NOT NULL,
        [Tipo] tinyint NOT NULL,
        [Fecha] date NOT NULL,
        [EmpleadoId] int NULL,
        [DepartamentoId] int NULL,
        [GeneradaPor] nvarchar(100) NOT NULL,
        [Observaciones] nvarchar(max) NULL,
        [DocumentoFirmadoId] int NULL,
        [CreadoEn] datetime2 NOT NULL,
        [CreadoPor] nvarchar(100) NOT NULL,
        [ModificadoEn] datetime2 NULL,
        [ModificadoPor] nvarchar(100) NULL,
        CONSTRAINT [PK_Responsivas] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Responsivas_Departamentos_DepartamentoId] FOREIGN KEY ([DepartamentoId]) REFERENCES [Departamentos] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Responsivas_Documentos_DocumentoFirmadoId] FOREIGN KEY ([DocumentoFirmadoId]) REFERENCES [Documentos] ([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_Responsivas_Empleados_EmpleadoId] FOREIGN KEY ([EmpleadoId]) REFERENCES [Empleados] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE TABLE [Bitacora] (
        [Id] int NOT NULL IDENTITY,
        [ActivoId] int NULL,
        [LineaMovilId] int NULL,
        [AsignacionId] int NULL,
        [Fecha] datetime2 NOT NULL,
        [Tipo] tinyint NOT NULL,
        [Detalle] nvarchar(2000) NOT NULL,
        [Usuario] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Bitacora] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Bitacora_Activos_ActivoId] FOREIGN KEY ([ActivoId]) REFERENCES [Activos] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Bitacora_LineasMoviles_LineaMovilId] FOREIGN KEY ([LineaMovilId]) REFERENCES [LineasMoviles] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE TABLE [Asignaciones] (
        [Id] int NOT NULL IDENTITY,
        [Tipo] tinyint NOT NULL,
        [ActivoId] int NULL,
        [LineaMovilId] int NULL,
        [EmpleadoId] int NULL,
        [DepartamentoId] int NULL,
        [ResponsivaEntregaId] int NOT NULL,
        [FechaAsignacion] date NOT NULL,
        [FechaCompromiso] date NULL,
        [AccesoriosEntregados] nvarchar(500) NULL,
        [ObservacionesEntrega] nvarchar(max) NULL,
        [AsignadoPor] nvarchar(100) NOT NULL,
        [FechaDevolucion] date NULL,
        [ResponsivaDevolucionId] int NULL,
        [AccesoriosDevueltos] nvarchar(500) NULL,
        [CondicionDevolucion] nvarchar(200) NULL,
        [ObservacionesDevolucion] nvarchar(max) NULL,
        [RecibidoPor] nvarchar(100) NULL,
        [CreadoEn] datetime2 NOT NULL,
        [CreadoPor] nvarchar(100) NOT NULL,
        [ModificadoEn] datetime2 NULL,
        [ModificadoPor] nvarchar(100) NULL,
        CONSTRAINT [PK_Asignaciones] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Asignaciones_FechaDevolucion] CHECK ([FechaDevolucion] IS NULL OR [FechaDevolucion] >= [FechaAsignacion]),
        CONSTRAINT [CK_Asignaciones_PrestamoConCompromiso] CHECK ([Tipo] <> 2 OR [FechaCompromiso] IS NOT NULL),
        CONSTRAINT [CK_Asignaciones_UnArticulo] CHECK (([ActivoId] IS NOT NULL AND [LineaMovilId] IS NULL) OR ([ActivoId] IS NULL AND [LineaMovilId] IS NOT NULL)),
        CONSTRAINT [CK_Asignaciones_UnPoseedor] CHECK (([EmpleadoId] IS NOT NULL AND [DepartamentoId] IS NULL) OR ([EmpleadoId] IS NULL AND [DepartamentoId] IS NOT NULL)),
        CONSTRAINT [FK_Asignaciones_Activos_ActivoId] FOREIGN KEY ([ActivoId]) REFERENCES [Activos] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Asignaciones_Departamentos_DepartamentoId] FOREIGN KEY ([DepartamentoId]) REFERENCES [Departamentos] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Asignaciones_Empleados_EmpleadoId] FOREIGN KEY ([EmpleadoId]) REFERENCES [Empleados] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Asignaciones_LineasMoviles_LineaMovilId] FOREIGN KEY ([LineaMovilId]) REFERENCES [LineasMoviles] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Asignaciones_Responsivas_ResponsivaDevolucionId] FOREIGN KEY ([ResponsivaDevolucionId]) REFERENCES [Responsivas] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Asignaciones_Responsivas_ResponsivaEntregaId] FOREIGN KEY ([ResponsivaEntregaId]) REFERENCES [Responsivas] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Activo', N'Categoria', N'Nombre') AND [object_id] = OBJECT_ID(N'[TiposActivo]'))
        SET IDENTITY_INSERT [TiposActivo] ON;
    EXEC(N'INSERT INTO [TiposActivo] ([Id], [Activo], [Categoria], [Nombre])
    VALUES (1, CAST(1 AS bit), 1, N''Celular''),
    (2, CAST(1 AS bit), 1, N''Tablet''),
    (3, CAST(1 AS bit), 1, N''GPS''),
    (10, CAST(1 AS bit), 2, N''Laptop''),
    (11, CAST(1 AS bit), 2, N''Computadora''),
    (12, CAST(1 AS bit), 2, N''Servidor''),
    (20, CAST(1 AS bit), 3, N''Monitor''),
    (21, CAST(1 AS bit), 3, N''Teclado''),
    (22, CAST(1 AS bit), 3, N''Mouse''),
    (23, CAST(1 AS bit), 3, N''Cámara''),
    (24, CAST(1 AS bit), 3, N''Micrófono''),
    (25, CAST(1 AS bit), 3, N''Tablet de dibujo''),
    (26, CAST(1 AS bit), 3, N''Escáner de códigos''),
    (27, CAST(1 AS bit), 3, N''Impresora de etiquetas''),
    (40, CAST(1 AS bit), 9, N''Teléfono fijo''),
    (41, CAST(1 AS bit), 9, N''Televisión''),
    (42, CAST(1 AS bit), 9, N''Audio/Video''),
    (43, CAST(1 AS bit), 9, N''Equipo de redes''),
    (44, CAST(1 AS bit), 9, N''Checador''),
    (45, CAST(1 AS bit), 9, N''Radio'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Activo', N'Categoria', N'Nombre') AND [object_id] = OBJECT_ID(N'[TiposActivo]'))
        SET IDENTITY_INSERT [TiposActivo] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Activos_AssetTag] ON [Activos] ([AssetTag]) WHERE [AssetTag] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE INDEX [IX_Activos_DepartamentoPropietarioId] ON [Activos] ([DepartamentoPropietarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE INDEX [IX_Activos_Imei1] ON [Activos] ([Imei1]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE INDEX [IX_Activos_NumeroPedimento] ON [Activos] ([NumeroPedimento]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Activos_Serie] ON [Activos] ([Serie]) WHERE [Serie] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE INDEX [IX_Activos_TipoActivoId] ON [Activos] ([TipoActivoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE INDEX [IX_Asignaciones_Activo_Historial] ON [Asignaciones] ([ActivoId], [FechaAsignacion]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE INDEX [IX_Asignaciones_DepartamentoId_FechaDevolucion] ON [Asignaciones] ([DepartamentoId], [FechaDevolucion]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE INDEX [IX_Asignaciones_EmpleadoId_FechaDevolucion] ON [Asignaciones] ([EmpleadoId], [FechaDevolucion]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE INDEX [IX_Asignaciones_Linea_Historial] ON [Asignaciones] ([LineaMovilId], [FechaAsignacion]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE INDEX [IX_Asignaciones_ResponsivaDevolucionId] ON [Asignaciones] ([ResponsivaDevolucionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE INDEX [IX_Asignaciones_ResponsivaEntregaId] ON [Asignaciones] ([ResponsivaEntregaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Asignaciones_Activo_Activa] ON [Asignaciones] ([ActivoId]) WHERE [ActivoId] IS NOT NULL AND [FechaDevolucion] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Asignaciones_Linea_Activa] ON [Asignaciones] ([LineaMovilId]) WHERE [LineaMovilId] IS NOT NULL AND [FechaDevolucion] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE INDEX [IX_Bitacora_ActivoId_Fecha] ON [Bitacora] ([ActivoId], [Fecha]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE INDEX [IX_Bitacora_LineaMovilId_Fecha] ON [Bitacora] ([LineaMovilId], [Fecha]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Departamentos_Nombre] ON [Departamentos] ([Nombre]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE INDEX [IX_Empleados_DepartamentoId] ON [Empleados] ([DepartamentoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Empleados_NumeroEmpleado] ON [Empleados] ([NumeroEmpleado]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE INDEX [IX_LineasMoviles_DepartamentoPropietarioId] ON [LineasMoviles] ([DepartamentoPropietarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_LineasMoviles_Numero] ON [LineasMoviles] ([Numero]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE INDEX [IX_Responsivas_DepartamentoId] ON [Responsivas] ([DepartamentoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE INDEX [IX_Responsivas_DocumentoFirmadoId] ON [Responsivas] ([DocumentoFirmadoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE INDEX [IX_Responsivas_EmpleadoId] ON [Responsivas] ([EmpleadoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Responsivas_Folio] ON [Responsivas] ([Folio]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TiposActivo_Nombre] ON [TiposActivo] ([Nombre]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130190421_Inicial'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261130190421_Inicial', N'10.0.15');
END;

COMMIT;
GO

