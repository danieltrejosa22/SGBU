CREATE DATABASE SGBU_DB;
GO
USE SGBU_DB;
GO

-- =============================================
-- 1. TABLAS ESTRUCTURALES E ÍNDICES
-- =============================================
CREATE TABLE Roles (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Nombre NVARCHAR(50) NOT NULL UNIQUE,
    LimitePrestamos INT NOT NULL DEFAULT 3,
    DiasPrestamo INT NOT NULL DEFAULT 7
);

CREATE TABLE Usuarios (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    CarnetDNI NVARCHAR(25) NOT NULL UNIQUE,
    NombreCompleto NVARCHAR(150) NOT NULL,
    Email NVARCHAR(120) NOT NULL UNIQUE,
    Telefono NVARCHAR(25) NOT NULL,
    PasswordHash NVARCHAR(255) NOT NULL,
    RolId INT NOT NULL,
    Activo BIT NOT NULL DEFAULT 1,
    FechaRegistro DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT FK_Usuarios_Roles FOREIGN KEY (RolId) REFERENCES Roles(Id)
);

CREATE TABLE RecursosBibliograficos (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    TipoRecurso NVARCHAR(20) NOT NULL CHECK (TipoRecurso IN ('Libro', 'Revista', 'Tesis')),
    ISBN NVARCHAR(20) NOT NULL UNIQUE,
    Titulo NVARCHAR(250) NOT NULL,
    Autor NVARCHAR(150) NOT NULL,
    Genero NVARCHAR(80) NOT NULL,
    AnioPublicacion INT NOT NULL CHECK (AnioPublicacion BETWEEN 1450 AND 2100),
    Stock INT NOT NULL CHECK (Stock >= 0),
    Ubicacion NVARCHAR(80) NOT NULL,
    Editorial NVARCHAR(120) NULL,
    NumeroPaginas INT NULL,
    NumeroEdicion INT NULL,
    Periodicidad NVARCHAR(50) NULL,
    Universidad NVARCHAR(150) NULL,
    GradoAcademico NVARCHAR(80) NULL,
    Activo BIT NOT NULL DEFAULT 1
);

CREATE TABLE Reservas (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    RecursoId INT NOT NULL,
    UsuarioId INT NOT NULL,
    FechaReserva DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    Estado NVARCHAR(20) NOT NULL DEFAULT 'Activa' CHECK (Estado IN ('Activa', 'Completada', 'Cancelada')),
    CONSTRAINT FK_Reservas_Recursos FOREIGN KEY (RecursoId) REFERENCES RecursosBibliograficos(Id),
    CONSTRAINT FK_Reservas_Usuarios FOREIGN KEY (UsuarioId) REFERENCES Usuarios(Id)
);

CREATE TABLE Prestamos (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    RecursoId INT NOT NULL,
    UsuarioId INT NOT NULL,
    FechaPrestamo DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FechaVencimiento DATETIME2 NOT NULL,
    FechaDevolucion DATETIME2 NULL,
    RenovacionesCount INT NOT NULL DEFAULT 0 CHECK (RenovacionesCount <= 1),
    Estado NVARCHAR(20) NOT NULL DEFAULT 'Activo' CHECK (Estado IN ('Activo', 'Devuelto', 'Vencido')),
    CONSTRAINT FK_Prestamos_Recursos FOREIGN KEY (RecursoId) REFERENCES RecursosBibliograficos(Id),
    CONSTRAINT FK_Prestamos_Usuarios FOREIGN KEY (UsuarioId) REFERENCES Usuarios(Id)
);

CREATE TABLE Multas (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    UsuarioId INT NOT NULL,
    PrestamoId INT NOT NULL,
    DiasRetraso INT NOT NULL,
    Monto DECIMAL(10,2) NOT NULL CHECK (Monto <= 2000.00),
    Estado NVARCHAR(20) NOT NULL DEFAULT 'Pendiente' CHECK (Estado IN ('Pendiente', 'Pagada')),
    FechaGeneracion DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FechaPago DATETIME2 NULL,
    CONSTRAINT FK_Multas_Usuarios FOREIGN KEY (UsuarioId) REFERENCES Usuarios(Id),
    CONSTRAINT FK_Multas_Prestamos FOREIGN KEY (PrestamoId) REFERENCES Prestamos(Id)
);

CREATE TABLE Auditoria (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    UsuarioId INT NULL,
    Accion NVARCHAR(100) NOT NULL,
    Detalle NVARCHAR(500) NOT NULL,
    FechaHora DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT FK_Auditoria_Usuarios FOREIGN KEY (UsuarioId) REFERENCES Usuarios(Id)
);

CREATE TABLE ConfiguracionSistema (
    Clave NVARCHAR(50) PRIMARY KEY,
    Valor NVARCHAR(200) NOT NULL
);

CREATE NONCLUSTERED INDEX IX_Recursos_Busqueda ON RecursosBibliograficos(Titulo, Autor, Genero) INCLUDE (ISBN, Stock, TipoRecurso);
CREATE NONCLUSTERED INDEX IX_Prestamos_Estado_Vencimiento ON Prestamos(Estado, FechaVencimiento) INCLUDE (UsuarioId, RecursoId);
CREATE NONCLUSTERED INDEX IX_Multas_Usuario_Estado ON Multas(UsuarioId, Estado) INCLUDE (Monto);
GO


CREATE OR ALTER PROCEDURE sp_ObtenerCatalogoPaginado
    @Filtro NVARCHAR(150) = NULL,
    @Pagina INT = 1,
    @TamanoPagina INT = 20,
    @TotalRegistros INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Offset INT = (@Pagina - 1) * @TamanoPagina;

    SELECT @TotalRegistros = COUNT(1)
    FROM RecursosBibliograficos
    WHERE Activo = 1
      AND (@Filtro IS NULL OR @Filtro = '' 
           OR ISBN LIKE '%' + @Filtro + '%'
           OR Titulo LIKE '%' + @Filtro + '%'
           OR Autor LIKE '%' + @Filtro + '%'
           OR Genero LIKE '%' + @Filtro + '%');

    SELECT Id, TipoRecurso, ISBN, Titulo, Autor, Genero, AnioPublicacion, Stock, Ubicacion,
           Editorial, NumeroPaginas, NumeroEdicion, Periodicidad, Universidad, GradoAcademico
    FROM RecursosBibliograficos
    WHERE Activo = 1
      AND (@Filtro IS NULL OR @Filtro = '' 
           OR ISBN LIKE '%' + @Filtro + '%'
           OR Titulo LIKE '%' + @Filtro + '%'
           OR Autor LIKE '%' + @Filtro + '%'
           OR Genero LIKE '%' + @Filtro + '%')
    ORDER BY Titulo ASC
    OFFSET @Offset ROWS FETCH NEXT @TamanoPagina ROWS ONLY;
END;
GO

CREATE OR ALTER PROCEDURE sp_RegistrarPrestamo
    @ISBN NVARCHAR(20),
    @CarnetDNI NVARCHAR(25),
    @PrestamoId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UsuarioId INT, @LimitePrestamos INT, @DiasPrestamo INT;
    DECLARE @RecursoId INT, @Stock INT;
    DECLARE @MultasPendientes INT, @PrestamosActivos INT;

    SELECT @UsuarioId = u.Id, @LimitePrestamos = r.LimitePrestamos, @DiasPrestamo = r.DiasPrestamo
    FROM Usuarios u
    INNER JOIN Roles r ON u.RolId = r.Id
    WHERE u.CarnetDNI = @CarnetDNI AND u.Activo = 1;

    IF @UsuarioId IS NULL
        THROW 50001, 'El usuario no existe o está inactivo.', 1;

    SELECT @MultasPendientes = COUNT(1) FROM Multas WHERE UsuarioId = @UsuarioId AND Estado = 'Pendiente';
    IF @MultasPendientes > 0
        THROW 50002, 'El usuario tiene multas pendientes. Préstamo bloqueado.', 1;

    SELECT @PrestamosActivos = COUNT(1) FROM Prestamos WHERE UsuarioId = @UsuarioId AND Estado IN ('Activo', 'Vencido');
    IF @PrestamosActivos >= @LimitePrestamos
        THROW 50003, 'El usuario alcanzó el límite máximo de préstamos concurrentes.', 1;

    SELECT @RecursoId = Id, @Stock = Stock FROM RecursosBibliograficos WHERE ISBN = @ISBN AND Activo = 1;
    IF @RecursoId IS NULL
        THROW 50004, 'El recurso bibliográfico no existe.', 1;
    IF @Stock <= 0
        THROW 50005, 'No hay stock disponible para este recurso.', 1;

    UPDATE RecursosBibliograficos SET Stock = Stock - 1 WHERE Id = @RecursoId;

    INSERT INTO Prestamos (RecursoId, UsuarioId, FechaPrestamo, FechaVencimiento, Estado)
    VALUES (@RecursoId, @UsuarioId, SYSDATETIME(), DATEADD(DAY, @DiasPrestamo, SYSDATETIME()), 'Activo');

    SET @PrestamoId = SCOPE_IDENTITY();
END;
GO

CREATE OR ALTER PROCEDURE sp_RegistrarDevolucion
    @PrestamoId INT,
    @MontoMulta DECIMAL(10,2) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @RecursoId INT, @UsuarioId INT, @FechaVencimiento DATETIME2, @Estado NVARCHAR(20);
    DECLARE @DiasRetraso INT = 0;
    DECLARE @TarifaDiaria DECIMAL(10,2) = 50.00;
    DECLARE @TopeMulta DECIMAL(10,2) = 2000.00;

    SELECT @TarifaDiaria = TRY_CAST(Valor AS DECIMAL(10,2)) FROM ConfiguracionSistema WHERE Clave = 'MultaPorDia';
    SELECT @TopeMulta = TRY_CAST(Valor AS DECIMAL(10,2)) FROM ConfiguracionSistema WHERE Clave = 'MultaTope';
    IF @TarifaDiaria IS NULL SET @TarifaDiaria = 50.00;
    IF @TopeMulta IS NULL SET @TopeMulta = 2000.00;

    SELECT @RecursoId = RecursoId, @UsuarioId = UsuarioId, @FechaVencimiento = FechaVencimiento, @Estado = Estado
    FROM Prestamos WHERE Id = @PrestamoId;

    IF @RecursoId IS NULL OR @Estado = 'Devuelto'
        THROW 50006, 'El préstamo no existe o ya fue devuelto.', 1;

    SET @MontoMulta = 0;
    IF SYSDATETIME() > @FechaVencimiento
    BEGIN
        SET @DiasRetraso = DATEDIFF(DAY, @FechaVencimiento, SYSDATETIME());
        IF @DiasRetraso > 0
        BEGIN
            SET @MontoMulta = @DiasRetraso * @TarifaDiaria;
            IF @MontoMulta > @TopeMulta SET @MontoMulta = @TopeMulta;

            INSERT INTO Multas (UsuarioId, PrestamoId, DiasRetraso, Monto, Estado)
            VALUES (@UsuarioId, @PrestamoId, @DiasRetraso, @MontoMulta, 'Pendiente');
        END
    END

    UPDATE Prestamos
    SET FechaDevolucion = SYSDATETIME(), Estado = 'Devuelto'
    WHERE Id = @PrestamoId;

    UPDATE RecursosBibliograficos
    SET Stock = Stock + 1
    WHERE Id = @RecursoId;
END;
GO


INSERT INTO Roles (Nombre, LimitePrestamos, DiasPrestamo) VALUES
('Administrador', 10, 30),
('Profesor', 6, 15),
('Estudiante', 3, 7),
('Administrativo', 4, 10);

-- Password para todos los usuarios seed: Admin123*
-- Usuarios genéricos por rol (Contraseña para todos: Admin123*)
INSERT INTO Usuarios (CarnetDNI, NombreCompleto, Email, Telefono, PasswordHash, RolId) VALUES
('ADMIN-001', 'Administrador General', 'admin@sgbu.edu', '8888-0001', '$2a$11$rBn2G8m0yL6E6f6Q9t5zWeH6v2h7K3xM4yN8pQ1wR5tY9uI0oP2aC', 1),
('PROF-001', 'Profesor Universitario', 'profesor@sgbu.edu', '8888-0002', '$2a$11$rBn2G8m0yL6E6f6Q9t5zWeH6v2h7K3xM4yN8pQ1wR5tY9uI0oP2aC', 2),
('EST-001', 'Estudiante Regular', 'estudiante@sgbu.edu', '8888-0003', '$2a$11$rBn2G8m0yL6E6f6Q9t5zWeH6v2h7K3xM4yN8pQ1wR5tY9uI0oP2aC', 3),
('ADM-001', 'Personal Administrativo', 'administrativo@sgbu.edu', '8888-0004', '$2a$11$rBn2G8m0yL6E6f6Q9t5zWeH6v2h7K3xM4yN8pQ1wR5tY9uI0oP2aC', 4);

INSERT INTO ConfiguracionSistema (Clave, Valor) VALUES
('Tema', 'Claro'),
('Idioma', 'ES'),
('MultaPorDia', '50'),
('MultaTope', '2000'),
('RutaRespaldoAuto', 'C:\SGBU_Backups');

-- Libros variados
INSERT INTO RecursosBibliograficos (TipoRecurso, ISBN, Titulo, Autor, Genero, AnioPublicacion, Stock, Ubicacion, Editorial, NumeroPaginas)
VALUES 
('Libro', '9788420412146', 'Cien años de soledad', 'Gabriel García Márquez', 'Literatura', 1967, 6, 'Estante L-01', 'Sudamericana', 496),
('Libro', '9788497592208', 'El Principito', 'Antoine de Saint-Exupéry', 'Ficción', 1943, 4, 'Estante L-05', 'Salamandra', 96),
('Libro', '9788499924526', 'Sapiens: De animales a dioses', 'Yuval Noah Harari', 'Historia', 2014, 5, 'Estante H-10', 'Debate', 496);

-- Revistas académicas y científicas
INSERT INTO RecursosBibliograficos (TipoRecurso, ISBN, Titulo, Autor, Genero, AnioPublicacion, Stock, Ubicacion, NumeroEdicion, Periodicidad)
VALUES 
('Revista', '9770028083002', 'National Geographic en Español', 'National Geographic Society', 'Ciencia y Naturaleza', 2025, 3, 'Hemeroteca H-01', 142, 'Mensual'),
('Revista', '9770036807003', 'Investigación y Ciencia', 'Prensa Científica', 'Divulgación Científica', 2024, 2, 'Hemeroteca H-04', 89, 'Bimestral');

-- Tesis universitarias
INSERT INTO RecursosBibliograficos (TipoRecurso, ISBN, Titulo, Autor, Genero, AnioPublicacion, Stock, Ubicacion, Universidad, GradoAcademico)
VALUES 
('Tesis', '9789968123457', 'Impacto de las Energías Renovables en la Matriz Eléctrica', 'Laura Méndez Solís', 'Ingeniería Ambiental', 2025, 2, 'Archivo T-02', 'Universidad Hispanoamericana', 'Licenciatura'),
('Tesis', '9789968543217', 'Estrategias de Marketing Digital para PYMES Costarricenses', 'Andrés Vargas Mora', 'Administración de Empresas', 2024, 3, 'Archivo T-07', 'Universidad Hispanoamericana', 'Maestría');
