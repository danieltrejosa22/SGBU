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


-- =============================================
-- 3. DATOS INICIALES (SEED DATA) - U. INNOVACIÓN
-- =============================================

INSERT INTO Roles (Nombre, LimitePrestamos, DiasPrestamo) VALUES
(N'Administrador', 10, 30),
(N'Profesor', 6, 15),
(N'Estudiante', 3, 7),
(N'Administrativo', 4, 10);

-- Contraseña para todos los usuarios iniciales: Admin123*
INSERT INTO Usuarios (CarnetDNI, NombreCompleto, Email, Telefono, PasswordHash, RolId, Activo) VALUES
(N'ADMIN-001', N'Administrador General', N'admin@uinnovacion.edu', N'8888-0001', N'$2a$11$rBn2G8m0yL6E6f6Q9t5zWeH6v2h7K3xM4yN8pQ1wR5tY9uI0oP2aC', 1, 1),
(N'PROF-001', N'Dr. Carlos Mendoza Mora', N'profesor@uinnovacion.edu', N'8888-0002', N'$2a$11$rBn2G8m0yL6E6f6Q9t5zWeH6v2h7K3xM4yN8pQ1wR5tY9uI0oP2aC', 2, 1),
(N'PROF-002', N'M.Sc. Elena Solano Vargas', N'elena.solano@uinnovacion.edu', N'8888-0005', N'$2a$11$rBn2G8m0yL6E6f6Q9t5zWeH6v2h7K3xM4yN8pQ1wR5tY9uI0oP2aC', 2, 1),
(N'EST-001', N'Daniel Trejos Avilés', N'estudiante@uinnovacion.edu', N'8888-0003', N'$2a$11$rBn2G8m0yL6E6f6Q9t5zWeH6v2h7K3xM4yN8pQ1wR5tY9uI0oP2aC', 3, 1),
(N'EST-002', N'Valeria Rojas Quesada', N'valeria.rojas@uinnovacion.edu', N'8888-0006', N'$2a$11$rBn2G8m0yL6E6f6Q9t5zWeH6v2h7K3xM4yN8pQ1wR5tY9uI0oP2aC', 3, 1),
(N'EST-003', N'Sebastián Castro Jiménez', N'sebastian.castro@uinnovacion.edu', N'8888-0007', N'$2a$11$rBn2G8m0yL6E6f6Q9t5zWeH6v2h7K3xM4yN8pQ1wR5tY9uI0oP2aC', 3, 1),
(N'ADM-001', N'Sofía Valverde Chacón', N'administrativo@uinnovacion.edu', N'8888-0004', N'$2a$11$rBn2G8m0yL6E6f6Q9t5zWeH6v2h7K3xM4yN8pQ1wR5tY9uI0oP2aC', 4, 1);

INSERT INTO ConfiguracionSistema (Clave, Valor) VALUES
(N'Tema', N'Claro'),
(N'Idioma', N'ES'),
(N'MultaPorDia', N'50'),
(N'MultaTope', N'2000'),
(N'RutaRespaldoAuto', N'C:\SGBU_Backups');

-- Libros (incluye libros con stock <= 3 para probar alertas de stock crítico)
INSERT INTO RecursosBibliograficos (TipoRecurso, ISBN, Titulo, Autor, Genero, AnioPublicacion, Stock, Ubicacion, Editorial, NumeroPaginas)
VALUES 
(N'Libro', N'9788420412146', N'Cien años de soledad', N'Gabriel García Márquez', N'Literatura', 1967, 6, N'Estante L-01', N'Sudamericana', 496),
(N'Libro', N'9788497592208', N'El Principito', N'Antoine de Saint-Exupéry', N'Ficción', 1943, 4, N'Estante L-05', N'Salamandra', 96),
(N'Libro', N'9788499924526', N'Sapiens: De animales a dioses', N'Yuval Noah Harari', N'Historia', 2014, 5, N'Estante H-10', N'Debate', 496),
(N'Libro', N'9780132350884', N'Clean Code: Manual de estilo para el desarrollo ágil de software', N'Robert C. Martin', N'Ingeniería de Software', 2008, 2, N'Estante I-01', N'Prentice Hall', 464),
(N'Libro', N'9788448190330', N'Fundamentos de Bases de Datos', N'Abraham Silberschatz', N'Bases de Datos', 2014, 3, N'Estante I-04', N'McGraw-Hill', 1008),
(N'Libro', N'9786073238458', N'Cálculo de una variable: Trascendentes tempranas', N'James Stewart', N'Matemáticas', 2018, 7, N'Estante M-02', N'Cengage Learning', 792),
(N'Libro', N'9788420681863', N'1984', N'George Orwell', N'Ciencia Ficción', 1949, 1, N'Estante L-08', N'Alianza Editorial', 352);

-- Revistas académicas y científicas
INSERT INTO RecursosBibliograficos (TipoRecurso, ISBN, Titulo, Autor, Genero, AnioPublicacion, Stock, Ubicacion, NumeroEdicion, Periodicidad)
VALUES 
(N'Revista', N'9770028083002', N'National Geographic en Español', N'National Geographic Society', N'Ciencia y Naturaleza', 2025, 3, N'Hemeroteca H-01', 142, N'Mensual'),
(N'Revista', N'9770036807003', N'Investigación y Ciencia', N'Prensa Científica', N'Divulgación Científica', 2024, 2, N'Hemeroteca H-04', 89, N'Bimestral'),
(N'Revista', N'9771045921004', N'IEEE Software Magazine', N'IEEE Computer Society', N'Tecnología e Ingeniería', 2026, 4, N'Hemeroteca H-06', 43, N'Bimestral'),
(N'Revista', N'9771659283009', N'Revista Tecnología en Marcha', N'Editorial Tecnológica', N'Ingeniería y Ciencias', 2025, 5, N'Hemeroteca H-02', 38, N'Trimestral');

-- Tesis universitarias
INSERT INTO RecursosBibliograficos (TipoRecurso, ISBN, Titulo, Autor, Genero, AnioPublicacion, Stock, Ubicacion, Universidad, GradoAcademico)
VALUES 
(N'Tesis', N'9789968123457', N'Impacto de las Energías Renovables en la Matriz Eléctrica', N'Laura Méndez Solís', N'Ingeniería Ambiental', 2025, 2, N'Archivo T-02', N'Universidad Innovación', N'Licenciatura'),
(N'Tesis', N'9789968543217', N'Estrategias de Marketing Digital para PYMES Costarricenses', N'Andrés Vargas Mora', N'Administración de Empresas', 2024, 3, N'Archivo T-07', N'Universidad Innovación', N'Maestría'),
(N'Tesis', N'9789968001122', N'Arquitectura de Microservicios y Seguridad en Sistemas Académicos', N'Mariana Salas Pineda', N'Ingeniería en Sistemas', 2026, 2, N'Archivo T-10', N'Universidad Innovación', N'Licenciatura');

-- =============================================
-- 4. MOVIMIENTOS INICIALES (PRÉSTAMOS, MULTAS Y RESERVAS)
-- =============================================

-- Préstamos: 2 Activos, 1 Vencido (para probar alertas y bloqueos) y 2 Devueltos
INSERT INTO Prestamos (RecursoId, UsuarioId, FechaPrestamo, FechaVencimiento, FechaDevolucion, RenovacionesCount, Estado) VALUES
(4, 4, DATEADD(DAY, -2, SYSDATETIME()), DATEADD(DAY, 5, SYSDATETIME()), NULL, 0, N'Activo'),
(6, 2, DATEADD(DAY, -4, SYSDATETIME()), DATEADD(DAY, 11, SYSDATETIME()), NULL, 1, N'Activo'),
(5, 5, DATEADD(DAY, -12, SYSDATETIME()), DATEADD(DAY, -5, SYSDATETIME()), NULL, 0, N'Vencido'),
(1, 4, DATEADD(DAY, -20, SYSDATETIME()), DATEADD(DAY, -13, SYSDATETIME()), DATEADD(DAY, -14, SYSDATETIME()), 0, N'Devuelto'),
(8, 6, DATEADD(DAY, -15, SYSDATETIME()), DATEADD(DAY, -8, SYSDATETIME()), DATEADD(DAY, -3, SYSDATETIME()), 0, N'Devuelto');

-- Multas: 1 Pendiente (asociada al préstamo vencido de EST-002) y 1 Pagada (histórica de EST-003)
INSERT INTO Multas (UsuarioId, PrestamoId, DiasRetraso, Monto, Estado, FechaGeneracion, FechaPago) VALUES
(5, 3, 5, 250.00, N'Pendiente', DATEADD(DAY, -5, SYSDATETIME()), NULL),
(6, 5, 5, 250.00, N'Pagada', DATEADD(DAY, -3, SYSDATETIME()), DATEADD(DAY, -1, SYSDATETIME()));

-- Reservas de prueba
INSERT INTO Reservas (RecursoId, UsuarioId, FechaReserva, Estado) VALUES
(4, 6, DATEADD(HOUR, -6, SYSDATETIME()), N'Activa'),
(7, 3, DATEADD(DAY, -1, SYSDATETIME()), N'Activa');

-- Registros iniciales de Auditoría
INSERT INTO Auditoria (UsuarioId, Accion, Detalle, FechaHora) VALUES
(1, N'INICIALIZACION_SISTEMA', N'Carga inicial de catálogo, roles y usuarios de Universidad Innovación.', DATEADD(DAY, -20, SYSDATETIME())),
(1, N'REGISTRO_PRESTAMO', N'Préstamo registrado para el carnet EST-001 (ISBN 9780132350884).', DATEADD(DAY, -2, SYSDATETIME())),
(1, N'GENERACION_MULTA', N'Multa pendiente generada por 5 días de retraso al usuario EST-002.', DATEADD(DAY, -5, SYSDATETIME()));
GO
