SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;

BEGIN TRANSACTION;
GO

CREATE TABLE [Categorias] (
    [Id] nvarchar(100) NOT NULL,
    [Nombre] nvarchar(100) NOT NULL,
    CONSTRAINT [PK_Categorias] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [Competencias] (
    [Id] nvarchar(100) NOT NULL,
    [Nombre] nvarchar(100) NOT NULL,
    [Categoria] nvarchar(100) NULL,
    CONSTRAINT [PK_Competencias] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [Usuarios] (
    [Id] nvarchar(32) NOT NULL,
    [Nombre] nvarchar(100) NOT NULL,
    [PrimerApellido] nvarchar(100) NOT NULL,
    [SegundoApellido] nvarchar(100) NOT NULL,
    [Correo] nvarchar(254) NOT NULL,
    [Hash] nvarchar(256) NOT NULL,
    [TipoMiembro] nvarchar(20) NOT NULL,
    [Carrera] nvarchar(150) NOT NULL,
    [Descripcion] nvarchar(1000) NOT NULL,
    [Disponible] bit NOT NULL,
    [Activo] bit NOT NULL,
    [AceptaTerminos] bit NOT NULL,
    [Intereses] nvarchar(max) NOT NULL,
    [Portafolio] nvarchar(300) NOT NULL,
    [FechaModificacion] datetime2 NOT NULL,
    CONSTRAINT [PK_Usuarios] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Usuarios_TipoMiembro] CHECK (TipoMiembro IN (N'estudiante', N'docente', N'administrativo'))
);
GO


CREATE TABLE [Iniciativas] (
    [Id] nvarchar(32) NOT NULL,
    [Titulo] nvarchar(80) NOT NULL,
    [Tipo] nvarchar(10) NOT NULL,
    [Resumen] nvarchar(200) NOT NULL,
    [Descripcion] nvarchar(1000) NOT NULL,
    [Problema] nvarchar(500) NOT NULL,
    [Beneficiarios] nvarchar(150) NOT NULL,
    [CategoriaId] nvarchar(100) NOT NULL,
    [ParticipantesEstimados] int NOT NULL,
    [Visibilidad] nvarchar(20) NOT NULL,
    [Estado] nvarchar(30) NOT NULL,
    [PropietarioId] nvarchar(32) NOT NULL,
    [FechaCreacion] datetime2 NOT NULL,
    [FechaModificacion] datetime2 NOT NULL,
    [Version] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_Iniciativas] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Iniciativas_Estado] CHECK (Estado IN (N'Borrador', N'Publicada', N'En formación de equipo', N'Convertida', N'Archivada')),
    CONSTRAINT [CK_Iniciativas_Participantes] CHECK (ParticipantesEstimados BETWEEN 1 AND 50),
    CONSTRAINT [CK_Iniciativas_Tipo] CHECK (Tipo IN (N'Idea', N'Necesidad', N'Reto')),
    CONSTRAINT [CK_Iniciativas_Visibilidad] CHECK (Visibilidad IN (N'publica', N'institucional', N'restringida', N'privada')),
    CONSTRAINT [FK_Iniciativas_Categorias_CategoriaId] FOREIGN KEY ([CategoriaId]) REFERENCES [Categorias] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Iniciativas_Usuarios_PropietarioId] FOREIGN KEY ([PropietarioId]) REFERENCES [Usuarios] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [Sesiones] (
    [Id] nvarchar(64) NOT NULL,
    [UsuarioId] nvarchar(32) NOT NULL,
    [Expira] datetime2 NOT NULL,
    CONSTRAINT [PK_Sesiones] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Sesiones_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [UsuarioCompetencias] (
    [UsuarioId] nvarchar(32) NOT NULL,
    [CompetenciaId] nvarchar(100) NOT NULL,
    [Orden] int NOT NULL,
    CONSTRAINT [PK_UsuarioCompetencias] PRIMARY KEY ([UsuarioId], [CompetenciaId]),
    CONSTRAINT [FK_UsuarioCompetencias_Competencias_CompetenciaId] FOREIGN KEY ([CompetenciaId]) REFERENCES [Competencias] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UsuarioCompetencias_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [EtiquetasIniciativa] (
    [IniciativaId] nvarchar(32) NOT NULL,
    [Texto] nvarchar(20) NOT NULL,
    [Orden] int NOT NULL,
    CONSTRAINT [PK_EtiquetasIniciativa] PRIMARY KEY ([IniciativaId], [Texto]),
    CONSTRAINT [FK_EtiquetasIniciativa_Iniciativas_IniciativaId] FOREIGN KEY ([IniciativaId]) REFERENCES [Iniciativas] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [IniciativaCompetencias] (
    [IniciativaId] nvarchar(32) NOT NULL,
    [CompetenciaId] nvarchar(100) NOT NULL,
    [Orden] int NOT NULL,
    CONSTRAINT [PK_IniciativaCompetencias] PRIMARY KEY ([IniciativaId], [CompetenciaId]),
    CONSTRAINT [FK_IniciativaCompetencias_Competencias_CompetenciaId] FOREIGN KEY ([CompetenciaId]) REFERENCES [Competencias] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_IniciativaCompetencias_Iniciativas_IniciativaId] FOREIGN KEY ([IniciativaId]) REFERENCES [Iniciativas] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [MiembrosEquipo] (
    [IniciativaId] nvarchar(32) NOT NULL,
    [UsuarioId] nvarchar(32) NOT NULL,
    [Rol] nvarchar(100) NOT NULL,
    [FechaIncorporacion] datetime2 NOT NULL,
    CONSTRAINT [PK_MiembrosEquipo] PRIMARY KEY ([IniciativaId], [UsuarioId]),
    CONSTRAINT [FK_MiembrosEquipo_Iniciativas_IniciativaId] FOREIGN KEY ([IniciativaId]) REFERENCES [Iniciativas] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_MiembrosEquipo_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [RetirosEquipo] (
    [Id] bigint NOT NULL IDENTITY,
    [IniciativaId] nvarchar(32) NOT NULL,
    [UsuarioId] nvarchar(32) NOT NULL,
    [FechaRetiro] datetime2 NOT NULL,
    CONSTRAINT [PK_RetirosEquipo] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_RetirosEquipo_Iniciativas_IniciativaId] FOREIGN KEY ([IniciativaId]) REFERENCES [Iniciativas] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RetirosEquipo_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [Solicitudes] (
    [Id] nvarchar(32) NOT NULL,
    [IniciativaId] nvarchar(32) NOT NULL,
    [SolicitanteId] nvarchar(32) NOT NULL,
    [Mensaje] nvarchar(2000) NOT NULL,
    [Disponibilidad] nvarchar(300) NOT NULL,
    [RolSolicitado] nvarchar(100) NOT NULL,
    [Estado] nvarchar(10) NOT NULL,
    [Version] uniqueidentifier NOT NULL,
    [FechaCreacion] datetime2 NOT NULL,
    [FechaDecision] datetime2 NULL,
    [Respuesta] nvarchar(2000) NOT NULL,
    CONSTRAINT [PK_Solicitudes] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Solicitudes_Estado] CHECK (Estado IN (N'pendiente', N'aceptada', N'rechazada', N'cancelada')),
    CONSTRAINT [FK_Solicitudes_Iniciativas_IniciativaId] FOREIGN KEY ([IniciativaId]) REFERENCES [Iniciativas] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Solicitudes_Usuarios_SolicitanteId] FOREIGN KEY ([SolicitanteId]) REFERENCES [Usuarios] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [SolicitudCompetencias] (
    [SolicitudId] nvarchar(32) NOT NULL,
    [CompetenciaId] nvarchar(100) NOT NULL,
    [Orden] int NOT NULL,
    CONSTRAINT [PK_SolicitudCompetencias] PRIMARY KEY ([SolicitudId], [CompetenciaId]),
    CONSTRAINT [FK_SolicitudCompetencias_Competencias_CompetenciaId] FOREIGN KEY ([CompetenciaId]) REFERENCES [Competencias] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SolicitudCompetencias_Solicitudes_SolicitudId] FOREIGN KEY ([SolicitudId]) REFERENCES [Solicitudes] ([Id]) ON DELETE CASCADE
);
GO


IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Nombre') AND [object_id] = OBJECT_ID(N'[Categorias]'))
    SET IDENTITY_INSERT [Categorias] ON;
INSERT INTO [Categorias] ([Id], [Nombre])
VALUES (N'Cultura y creatividad', N'Cultura y creatividad'),
(N'Educación', N'Educación'),
(N'Emprendimiento', N'Emprendimiento'),
(N'Gestión comunitaria', N'Gestión comunitaria'),
(N'Impacto social', N'Impacto social'),
(N'Medio ambiente', N'Medio ambiente'),
(N'Negocios y emprendimiento', N'Negocios y emprendimiento'),
(N'Otro', N'Otro'),
(N'Salud', N'Salud'),
(N'Salud y bienestar', N'Salud y bienestar'),
(N'Sostenibilidad', N'Sostenibilidad'),
(N'Tecnología', N'Tecnología');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Nombre') AND [object_id] = OBJECT_ID(N'[Categorias]'))
    SET IDENTITY_INSERT [Categorias] OFF;
GO


IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Categoria', N'Nombre') AND [object_id] = OBJECT_ID(N'[Competencias]'))
    SET IDENTITY_INSERT [Competencias] ON;
INSERT INTO [Competencias] ([Id], [Categoria], [Nombre])
VALUES (N'Análisis de datos', N'Colaboración', N'Análisis de datos'),
(N'Bases de datos', N'Colaboración', N'Bases de datos'),
(N'Diseño de interfaces', N'Colaboración', N'Diseño de interfaces'),
(N'Fotografía', N'Colaboración', N'Fotografía'),
(N'Gestión de proyectos', N'Colaboración', N'Gestión de proyectos'),
(N'JavaScript', N'Colaboración', N'JavaScript'),
(N'Marketing digital', N'Colaboración', N'Marketing digital'),
(N'Node.js', N'Colaboración', N'Node.js'),
(N'React', N'Colaboración', N'React'),
(N'Redacción', N'Colaboración', N'Redacción');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Categoria', N'Nombre') AND [object_id] = OBJECT_ID(N'[Competencias]'))
    SET IDENTITY_INSERT [Competencias] OFF;
GO


CREATE INDEX [IX_IniciativaCompetencias_CompetenciaId] ON [IniciativaCompetencias] ([CompetenciaId]);
GO


CREATE INDEX [IX_Iniciativas_CategoriaId] ON [Iniciativas] ([CategoriaId]);
GO


CREATE INDEX [IX_Iniciativas_PropietarioId] ON [Iniciativas] ([PropietarioId]);
GO


CREATE INDEX [IX_MiembrosEquipo_UsuarioId] ON [MiembrosEquipo] ([UsuarioId]);
GO


CREATE INDEX [IX_RetirosEquipo_IniciativaId] ON [RetirosEquipo] ([IniciativaId]);
GO


CREATE INDEX [IX_RetirosEquipo_UsuarioId] ON [RetirosEquipo] ([UsuarioId]);
GO


CREATE INDEX [IX_Sesiones_Expira] ON [Sesiones] ([Expira]);
GO


CREATE INDEX [IX_Sesiones_UsuarioId] ON [Sesiones] ([UsuarioId]);
GO


CREATE INDEX [IX_SolicitudCompetencias_CompetenciaId] ON [SolicitudCompetencias] ([CompetenciaId]);
GO


CREATE INDEX [IX_Solicitudes_IniciativaId_FechaCreacion] ON [Solicitudes] ([IniciativaId], [FechaCreacion]);
GO


CREATE UNIQUE INDEX [IX_Solicitudes_IniciativaId_SolicitanteId] ON [Solicitudes] ([IniciativaId], [SolicitanteId]) WHERE Estado = 'pendiente';
GO


CREATE INDEX [IX_Solicitudes_SolicitanteId_FechaCreacion] ON [Solicitudes] ([SolicitanteId], [FechaCreacion]);
GO


CREATE INDEX [IX_UsuarioCompetencias_CompetenciaId] ON [UsuarioCompetencias] ([CompetenciaId]);
GO


CREATE UNIQUE INDEX [IX_Usuarios_Correo] ON [Usuarios] ([Correo]);
GO

COMMIT TRANSACTION;
GO
