using System.Data;
using Microsoft.Data.SqlClient;
using SGBU.Data.Persistence;
using SGBU.Domain.Entities;
using SGBU.Domain.Interfaces;

namespace SGBU.Data.Repositories;

public class RecursoRepository : IRecursoRepository
{
    private readonly UnitOfWork _uow;
    public RecursoRepository(IUnitOfWork uow) => _uow = (UnitOfWork)uow;

    public async Task<(IEnumerable<RecursoBibliografico> Items, int TotalRegistros)> ObtenerPaginadoAsync(string? filtro, int pagina, int tamanoPagina)
    {
        var lista = new List<RecursoBibliografico>();
        using var cmd = new SqlCommand("sp_ObtenerCatalogoPaginado", _uow.Connection, _uow.Transaction)
        {
            CommandType = CommandType.StoredProcedure
        };

        cmd.Parameters.Add("@Filtro", SqlDbType.NVarChar, 150).Value = (object?)filtro ?? DBNull.Value;
        cmd.Parameters.Add("@Pagina", SqlDbType.Int).Value = pagina;
        cmd.Parameters.Add("@TamanoPagina", SqlDbType.Int).Value = tamanoPagina;

        var outParam = new SqlParameter("@TotalRegistros", SqlDbType.Int) { Direction = ParameterDirection.Output };
        cmd.Parameters.Add(outParam);

        using (var reader = await cmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
                lista.Add(MapearRecurso(reader));
        }

        int total = outParam.Value != DBNull.Value ? (int)outParam.Value : 0;
        return (lista, total);
    }

    public async Task<IEnumerable<RecursoBibliografico>> ObtenerTodosAsync()
    {
        var lista = new List<RecursoBibliografico>();
        const string sql = "SELECT * FROM RecursosBibliograficos WHERE Activo = 1 ORDER BY Titulo;";
        using var cmd = new SqlCommand(sql, _uow.Connection, _uow.Transaction);
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            lista.Add(MapearRecurso(reader));
        return lista;
    }

    public async Task<int> CrearAsync(RecursoBibliografico recurso)
    {
        const string sql = @"
            INSERT INTO RecursosBibliograficos 
            (TipoRecurso, ISBN, Titulo, Autor, Genero, AnioPublicacion, Stock, Ubicacion,
             Editorial, NumeroPaginas, NumeroEdicion, Periodicidad, Universidad, GradoAcademico)
            OUTPUT INSERTED.Id
            VALUES 
            (@TipoRecurso, @ISBN, @Titulo, @Autor, @Genero, @AnioPublicacion, @Stock, @Ubicacion,
             @Editorial, @NumeroPaginas, @NumeroEdicion, @Periodicidad, @Universidad, @GradoAcademico);";

        using var cmd = new SqlCommand(sql, _uow.Connection, _uow.Transaction);
        AgregarParametros(cmd, recurso);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    public async Task ActualizarAsync(RecursoBibliografico recurso)
    {
        const string sql = @"
            UPDATE RecursosBibliograficos SET
                ISBN = @ISBN, Titulo = @Titulo, Autor = @Autor, Genero = @Genero,
                AnioPublicacion = @AnioPublicacion, Stock = @Stock, Ubicacion = @Ubicacion,
                Editorial = @Editorial, NumeroPaginas = @NumeroPaginas,
                NumeroEdicion = @NumeroEdicion, Periodicidad = @Periodicidad,
                Universidad = @Universidad, GradoAcademico = @GradoAcademico
            WHERE Id = @Id;";

        using var cmd = new SqlCommand(sql, _uow.Connection, _uow.Transaction);
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = recurso.Id;
        AgregarParametros(cmd, recurso);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task EliminarLogicoAsync(int id)
    {
        const string sql = "UPDATE RecursosBibliograficos SET Activo = 0 WHERE Id = @Id;";
        using var cmd = new SqlCommand(sql, _uow.Connection, _uow.Transaction);
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        await cmd.ExecuteNonQueryAsync();
    }

    private static void AgregarParametros(SqlCommand cmd, RecursoBibliografico r)
    {
        cmd.Parameters.Add("@TipoRecurso", SqlDbType.NVarChar, 20).Value = r.TipoRecurso;
        cmd.Parameters.Add("@ISBN", SqlDbType.NVarChar, 20).Value = r.ISBN;
        cmd.Parameters.Add("@Titulo", SqlDbType.NVarChar, 250).Value = r.Titulo;
        cmd.Parameters.Add("@Autor", SqlDbType.NVarChar, 150).Value = r.Autor;
        cmd.Parameters.Add("@Genero", SqlDbType.NVarChar, 80).Value = r.Genero;
        cmd.Parameters.Add("@AnioPublicacion", SqlDbType.Int).Value = r.AnioPublicacion;
        cmd.Parameters.Add("@Stock", SqlDbType.Int).Value = r.Stock;
        cmd.Parameters.Add("@Ubicacion", SqlDbType.NVarChar, 80).Value = r.Ubicacion;

        cmd.Parameters.Add("@Editorial", SqlDbType.NVarChar, 120).Value = r is Libro l ? l.Editorial : DBNull.Value;
        cmd.Parameters.Add("@NumeroPaginas", SqlDbType.Int).Value = r is Libro l2 ? l2.NumeroPaginas : DBNull.Value;
        cmd.Parameters.Add("@NumeroEdicion", SqlDbType.Int).Value = r is Revista rev ? rev.NumeroEdicion : DBNull.Value;
        cmd.Parameters.Add("@Periodicidad", SqlDbType.NVarChar, 50).Value = r is Revista rev2 ? rev2.Periodicidad : DBNull.Value;
        cmd.Parameters.Add("@Universidad", SqlDbType.NVarChar, 150).Value = r is Tesis t ? t.Universidad : DBNull.Value;
        cmd.Parameters.Add("@GradoAcademico", SqlDbType.NVarChar, 80).Value = r is Tesis t2 ? t2.GradoAcademico : DBNull.Value;
    }

    private static RecursoBibliografico MapearRecurso(SqlDataReader reader)
    {
        string tipo = reader.GetString(reader.GetOrdinal("TipoRecurso"));
        RecursoBibliografico recurso = tipo switch
        {
            "Libro" => new Libro
            {
                Editorial = reader.IsDBNull(reader.GetOrdinal("Editorial")) ? "" : reader.GetString(reader.GetOrdinal("Editorial")),
                NumeroPaginas = reader.IsDBNull(reader.GetOrdinal("NumeroPaginas")) ? 0 : reader.GetInt32(reader.GetOrdinal("NumeroPaginas"))
            },
            "Revista" => new Revista
            {
                NumeroEdicion = reader.IsDBNull(reader.GetOrdinal("NumeroEdicion")) ? 0 : reader.GetInt32(reader.GetOrdinal("NumeroEdicion")),
                Periodicidad = reader.IsDBNull(reader.GetOrdinal("Periodicidad")) ? "" : reader.GetString(reader.GetOrdinal("Periodicidad"))
            },
            "Tesis" => new Tesis
            {
                Universidad = reader.IsDBNull(reader.GetOrdinal("Universidad")) ? "" : reader.GetString(reader.GetOrdinal("Universidad")),
                GradoAcademico = reader.IsDBNull(reader.GetOrdinal("GradoAcademico")) ? "" : reader.GetString(reader.GetOrdinal("GradoAcademico"))
            },
            _ => throw new InvalidOperationException($"Tipo de recurso desconocido: {tipo}")
        };

        recurso.Id = reader.GetInt32(reader.GetOrdinal("Id"));
        recurso.ISBN = reader.GetString(reader.GetOrdinal("ISBN"));
        recurso.Titulo = reader.GetString(reader.GetOrdinal("Titulo"));
        recurso.Autor = reader.GetString(reader.GetOrdinal("Autor"));
        recurso.Genero = reader.GetString(reader.GetOrdinal("Genero"));
        recurso.AnioPublicacion = reader.GetInt32(reader.GetOrdinal("AnioPublicacion"));
        recurso.Stock = reader.GetInt32(reader.GetOrdinal("Stock"));
        recurso.Ubicacion = reader.GetString(reader.GetOrdinal("Ubicacion"));
        return recurso;
    }
}

public class UsuarioRepository : IUsuarioRepository
{
    private readonly UnitOfWork _uow;
    public UsuarioRepository(IUnitOfWork uow) => _uow = (UnitOfWork)uow;

    public async Task<Usuario?> ObtenerPorEmailAsync(string email)
    {
        const string sql = @"
            SELECT u.Id, u.CarnetDNI, u.NombreCompleto, u.Email, u.Telefono, u.PasswordHash, u.RolId, r.Nombre
            FROM Usuarios u
            INNER JOIN Roles r ON u.RolId = r.Id
            WHERE u.Email = @Email AND u.Activo = 1;";

        using var cmd = new SqlCommand(sql, _uow.Connection, _uow.Transaction);
        cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 120).Value = email;

        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new Usuario
            {
                Id = reader.GetInt32(0),
                CarnetDNI = reader.GetString(1),
                NombreCompleto = reader.GetString(2),
                Email = reader.GetString(3),
                Telefono = reader.GetString(4),
                PasswordHash = reader.GetString(5),
                RolId = reader.GetInt32(6),
                RolNombre = reader.GetString(7)
            };
        }
        return null;
    }

    public async Task<IEnumerable<Usuario>> ObtenerTodosAsync()
    {
        var list = new List<Usuario>();
        const string sql = @"
            SELECT u.Id, u.CarnetDNI, u.NombreCompleto, u.Email, u.Telefono, u.PasswordHash, u.RolId, r.Nombre
            FROM Usuarios u INNER JOIN Roles r ON u.RolId = r.Id WHERE u.Activo = 1 ORDER BY u.NombreCompleto;";
        using var cmd = new SqlCommand(sql, _uow.Connection, _uow.Transaction);
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new Usuario
            {
                Id = reader.GetInt32(0),
                CarnetDNI = reader.GetString(1),
                NombreCompleto = reader.GetString(2),
                Email = reader.GetString(3),
                Telefono = reader.GetString(4),
                PasswordHash = reader.GetString(5),
                RolId = reader.GetInt32(6),
                RolNombre = reader.GetString(7)
            });
        }
        return list;
    }

    public async Task<IEnumerable<Rol>> ObtenerRolesAsync()
    {
        var list = new List<Rol>();
        const string sql = "SELECT Id, Nombre, LimitePrestamos, DiasPrestamo FROM Roles ORDER BY Id;";
        using var cmd = new SqlCommand(sql, _uow.Connection, _uow.Transaction);
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new Rol
            {
                Id = reader.GetInt32(0),
                Nombre = reader.GetString(1),
                LimitePrestamos = reader.GetInt32(2),
                DiasPrestamo = reader.GetInt32(3)
            });
        }
        return list;
    }

    public async Task<int> CrearAsync(Usuario usuario)
    {
        const string sql = @"
            INSERT INTO Usuarios (CarnetDNI, NombreCompleto, Email, Telefono, PasswordHash, RolId)
            OUTPUT INSERTED.Id
            VALUES (@CarnetDNI, @NombreCompleto, @Email, @Telefono, @PasswordHash, @RolId);";

        using var cmd = new SqlCommand(sql, _uow.Connection, _uow.Transaction);
        cmd.Parameters.Add("@CarnetDNI", SqlDbType.NVarChar, 25).Value = usuario.CarnetDNI;
        cmd.Parameters.Add("@NombreCompleto", SqlDbType.NVarChar, 150).Value = usuario.NombreCompleto;
        cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 120).Value = usuario.Email;
        cmd.Parameters.Add("@Telefono", SqlDbType.NVarChar, 25).Value = usuario.Telefono;
        cmd.Parameters.Add("@PasswordHash", SqlDbType.NVarChar, 255).Value = usuario.PasswordHash;
        cmd.Parameters.Add("@RolId", SqlDbType.Int).Value = usuario.RolId;
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    public async Task ActualizarAsync(Usuario usuario)
    {
        const string sql = @"
            UPDATE Usuarios SET CarnetDNI = @CarnetDNI, NombreCompleto = @NombreCompleto, 
            Email = @Email, Telefono = @Telefono, RolId = @RolId WHERE Id = @Id;";
        using var cmd = new SqlCommand(sql, _uow.Connection, _uow.Transaction);
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = usuario.Id;
        cmd.Parameters.Add("@CarnetDNI", SqlDbType.NVarChar, 25).Value = usuario.CarnetDNI;
        cmd.Parameters.Add("@NombreCompleto", SqlDbType.NVarChar, 150).Value = usuario.NombreCompleto;
        cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 120).Value = usuario.Email;
        cmd.Parameters.Add("@Telefono", SqlDbType.NVarChar, 25).Value = usuario.Telefono;
        cmd.Parameters.Add("@RolId", SqlDbType.Int).Value = usuario.RolId;
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task EliminarLogicoAsync(int id)
    {
        const string sql = "UPDATE Usuarios SET Activo = 0 WHERE Id = @Id;";
        using var cmd = new SqlCommand(sql, _uow.Connection, _uow.Transaction);
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        await cmd.ExecuteNonQueryAsync();
    }
}

public class PrestamoRepository : IPrestamoRepository
{
    private readonly UnitOfWork _uow;
    public PrestamoRepository(IUnitOfWork uow) => _uow = (UnitOfWork)uow;

    public async Task<IEnumerable<Prestamo>> ObtenerActivosYVencidosAsync()
    {
        var list = new List<Prestamo>();
        const string sql = @"
            SELECT p.Id, p.RecursoId, r.Titulo, r.ISBN, p.UsuarioId, u.NombreCompleto, u.CarnetDNI,
                   p.FechaPrestamo, p.FechaVencimiento, p.RenovacionesCount, p.Estado
            FROM Prestamos p
            INNER JOIN RecursosBibliograficos r ON p.RecursoId = r.Id
            INNER JOIN Usuarios u ON p.UsuarioId = u.Id
            WHERE p.Estado IN ('Activo', 'Vencido')
            ORDER BY p.FechaVencimiento ASC;";
        using var cmd = new SqlCommand(sql, _uow.Connection, _uow.Transaction);
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new Prestamo
            {
                Id = reader.GetInt32(0),
                RecursoId = reader.GetInt32(1),
                TituloRecurso = reader.GetString(2),
                ISBN = reader.GetString(3),
                UsuarioId = reader.GetInt32(4),
                NombreUsuario = reader.GetString(5),
                CarnetDNI = reader.GetString(6),
                FechaPrestamo = reader.GetDateTime(7),
                FechaVencimiento = reader.GetDateTime(8),
                RenovacionesCount = reader.GetInt32(9),
                Estado = reader.GetString(10)
            });
        }
        return list;
    }

    public async Task<IEnumerable<Prestamo>> ObtenerVencidosHoyAsync()
    {
        var list = new List<Prestamo>();
        const string sql = @"
            SELECT p.Id, p.RecursoId, r.Titulo, r.ISBN, p.UsuarioId, u.NombreCompleto, u.CarnetDNI,
                   p.FechaPrestamo, p.FechaVencimiento, p.RenovacionesCount, p.Estado
            FROM Prestamos p
            INNER JOIN RecursosBibliograficos r ON p.RecursoId = r.Id
            INNER JOIN Usuarios u ON p.UsuarioId = u.Id
            WHERE p.Estado IN ('Activo', 'Vencido') AND CAST(p.FechaVencimiento AS DATE) <= CAST(SYSDATETIME() AS DATE);";
        using var cmd = new SqlCommand(sql, _uow.Connection, _uow.Transaction);
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new Prestamo
            {
                Id = reader.GetInt32(0),
                RecursoId = reader.GetInt32(1),
                TituloRecurso = reader.GetString(2),
                ISBN = reader.GetString(3),
                UsuarioId = reader.GetInt32(4),
                NombreUsuario = reader.GetString(5),
                CarnetDNI = reader.GetString(6),
                FechaPrestamo = reader.GetDateTime(7),
                FechaVencimiento = reader.GetDateTime(8),
                RenovacionesCount = reader.GetInt32(9),
                Estado = reader.GetString(10)
            });
        }
        return list;
    }

    public async Task<int> RegistrarPrestamoAsync(string isbn, string carnetDni)
    {
        using var cmd = new SqlCommand("sp_RegistrarPrestamo", _uow.Connection, _uow.Transaction)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.Add("@ISBN", SqlDbType.NVarChar, 20).Value = isbn;
        cmd.Parameters.Add("@CarnetDNI", SqlDbType.NVarChar, 25).Value = carnetDni;
        var outId = new SqlParameter("@PrestamoId", SqlDbType.Int) { Direction = ParameterDirection.Output };
        cmd.Parameters.Add(outId);
        await cmd.ExecuteNonQueryAsync();
        return (int)outId.Value;
    }

    public async Task<decimal> RegistrarDevolucionAsync(int prestamoId)
    {
        using var cmd = new SqlCommand("sp_RegistrarDevolucion", _uow.Connection, _uow.Transaction)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.Add("@PrestamoId", SqlDbType.Int).Value = prestamoId;
        var outMulta = new SqlParameter("@MontoMulta", SqlDbType.Decimal) { Precision = 10, Scale = 2, Direction = ParameterDirection.Output };
        cmd.Parameters.Add(outMulta);
        await cmd.ExecuteNonQueryAsync();
        return (decimal)outMulta.Value;
    }

    public async Task<bool> RenovarPrestamoAsync(int prestamoId, int diasExtra)
    {
        const string sql = @"
            UPDATE p SET p.FechaVencimiento = DATEADD(DAY, @DiasExtra, p.FechaVencimiento), p.RenovacionesCount = 1
            FROM Prestamos p
            WHERE p.Id = @PrestamoId AND p.Estado = 'Activo' AND p.RenovacionesCount = 0
              AND NOT EXISTS (SELECT 1 FROM Reservas r WHERE r.RecursoId = p.RecursoId AND r.Estado = 'Activa');";
        using var cmd = new SqlCommand(sql, _uow.Connection, _uow.Transaction);
        cmd.Parameters.Add("@PrestamoId", SqlDbType.Int).Value = prestamoId;
        cmd.Parameters.Add("@DiasExtra", SqlDbType.Int).Value = diasExtra;
        return await cmd.ExecuteNonQueryAsync() > 0;
    }
}

public class MultaRepository : IMultaRepository
{
    private readonly UnitOfWork _uow;
    public MultaRepository(IUnitOfWork uow) => _uow = (UnitOfWork)uow;

    public async Task<IEnumerable<Multa>> ObtenerMultasAsync(string? estado = null, string? filtroUsuario = null)
    {
        var list = new List<Multa>();
        const string sql = @"
            SELECT m.Id, m.UsuarioId, u.NombreCompleto, u.CarnetDNI, m.PrestamoId, m.DiasRetraso, m.Monto, m.Estado, m.FechaGeneracion
            FROM Multas m INNER JOIN Usuarios u ON m.UsuarioId = u.Id
            WHERE (@Estado IS NULL OR @Estado = 'Todas' OR m.Estado = @Estado)
              AND (@Filtro IS NULL OR @Filtro = '' OR u.NombreCompleto LIKE '%' + @Filtro + '%' OR u.CarnetDNI LIKE '%' + @Filtro + '%')
            ORDER BY m.FechaGeneracion DESC;";
        using var cmd = new SqlCommand(sql, _uow.Connection, _uow.Transaction);
        cmd.Parameters.Add("@Estado", SqlDbType.NVarChar, 20).Value = (object?)estado ?? DBNull.Value;
        cmd.Parameters.Add("@Filtro", SqlDbType.NVarChar, 100).Value = (object?)filtroUsuario ?? DBNull.Value;
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new Multa
            {
                Id = reader.GetInt32(0),
                UsuarioId = reader.GetInt32(1),
                NombreUsuario = reader.GetString(2),
                CarnetDNI = reader.GetString(3),
                PrestamoId = reader.GetInt32(4),
                DiasRetraso = reader.GetInt32(5),
                Monto = reader.GetDecimal(6),
                Estado = reader.GetString(7),
                FechaGeneracion = reader.GetDateTime(8)
            });
        }
        return list;
    }

    public async Task PagarMultaAsync(int multaId)
    {
        const string sql = "UPDATE Multas SET Estado = 'Pagada', FechaPago = SYSDATETIME() WHERE Id = @Id AND Estado = 'Pendiente';";
        using var cmd = new SqlCommand(sql, _uow.Connection, _uow.Transaction);
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = multaId;
        await cmd.ExecuteNonQueryAsync();
    }
}

public class AuditoriaRepository : IAuditoriaRepository
{
    private readonly UnitOfWork _uow;
    public AuditoriaRepository(IUnitOfWork uow) => _uow = (UnitOfWork)uow;

    public async Task RegistrarAsync(int? usuarioId, string accion, string detalle)
    {
        const string sql = "INSERT INTO Auditoria (UsuarioId, Accion, Detalle) VALUES (@UsuarioId, @Accion, @Detalle);";
        using var cmd = new SqlCommand(sql, _uow.Connection, _uow.Transaction);
        cmd.Parameters.Add("@UsuarioId", SqlDbType.Int).Value = (object?)usuarioId ?? DBNull.Value;
        cmd.Parameters.Add("@Accion", SqlDbType.NVarChar, 100).Value = accion;
        cmd.Parameters.Add("@Detalle", SqlDbType.NVarChar, 500).Value = detalle;
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<IEnumerable<RegistroAuditoria>> ObtenerRecientesAsync(int top = 100)
    {
        var list = new List<RegistroAuditoria>();
        const string sql = @"
            SELECT TOP (@Top) a.Id, a.UsuarioId, ISNULL(u.NombreCompleto, 'Sistema'), a.Accion, a.Detalle, a.FechaHora
            FROM Auditoria a LEFT JOIN Usuarios u ON a.UsuarioId = u.Id
            ORDER BY a.FechaHora DESC;";
        using var cmd = new SqlCommand(sql, _uow.Connection, _uow.Transaction);
        cmd.Parameters.Add("@Top", SqlDbType.Int).Value = top;
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new RegistroAuditoria
            {
                Id = reader.GetInt32(0),
                UsuarioId = reader.IsDBNull(1) ? null : reader.GetInt32(1),
                UsuarioNombre = reader.GetString(2),
                Accion = reader.GetString(3),
                Detalle = reader.GetString(4),
                FechaHora = reader.GetDateTime(5)
            });
        }
        return list;
    }
}

public class ReporteRepository : IReporteRepository
{
    private readonly UnitOfWork _uow;
    public ReporteRepository(IUnitOfWork uow) => _uow = (UnitOfWork)uow;

    public async Task<DashboardEstadisticas> ObtenerEstadisticasDashboardAsync()
    {
        var stats = new DashboardEstadisticas();
        const string sql = @"
            SELECT 
                (SELECT ISNULL(SUM(Stock), 0) FROM RecursosBibliograficos WHERE Activo = 1),
                (SELECT COUNT(1) FROM Prestamos WHERE Estado = 'Activo'),
                (SELECT COUNT(1) FROM Prestamos WHERE Estado IN ('Activo', 'Vencido') AND CAST(FechaVencimiento AS DATE) <= CAST(SYSDATETIME() AS DATE)),
                (SELECT COUNT(DISTINCT UsuarioId) FROM Multas WHERE Estado = 'Pendiente'),
                (SELECT ISNULL(SUM(Monto), 0) FROM Multas WHERE Estado = 'Pendiente');";

        using (var cmd = new SqlCommand(sql, _uow.Connection, _uow.Transaction))
        using (var reader = await cmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                stats.TotalRecursos = reader.GetInt32(0);
                stats.PrestamosActivos = reader.GetInt32(1);
                stats.PrestamosVencidosHoy = reader.GetInt32(2);
                stats.UsuariosConMultas = reader.GetInt32(3);
                stats.TotalMultasPendientes = reader.GetDecimal(4);
            }
        }

        const string sqlTop = @"
            SELECT TOP 10 r.Titulo, r.ISBN, COUNT(p.Id) AS Total
            FROM Prestamos p INNER JOIN RecursosBibliograficos r ON p.RecursoId = r.Id
            GROUP BY r.Titulo, r.ISBN ORDER BY Total DESC;";
        using (var cmdTop = new SqlCommand(sqlTop, _uow.Connection, _uow.Transaction))
        using (var readerTop = await cmdTop.ExecuteReaderAsync())
        {
            while (await readerTop.ReadAsync())
            {
                stats.TopLibros.Add(new TopLibroItem
                {
                    Titulo = readerTop.GetString(0),
                    ISBN = readerTop.GetString(1),
                    CantidadPrestamos = readerTop.GetInt32(2)
                });
            }
        }

        return stats;
    }

    public async Task<IEnumerable<RecursoBibliografico>> ObtenerStockCriticoAsync(int umbral = 3)
    {
        var list = new List<RecursoBibliografico>();
        const string sql = "SELECT Id, ISBN, Titulo, Autor, Genero, Stock, Ubicacion FROM RecursosBibliograficos WHERE Activo = 1 AND Stock <= @Umbral ORDER BY Stock ASC;";
        using var cmd = new SqlCommand(sql, _uow.Connection, _uow.Transaction);
        cmd.Parameters.Add("@Umbral", SqlDbType.Int).Value = umbral;
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new Libro
            {
                Id = reader.GetInt32(0),
                ISBN = reader.GetString(1),
                Titulo = reader.GetString(2),
                Autor = reader.GetString(3),
                Genero = reader.GetString(4),
                Stock = reader.GetInt32(5),
                Ubicacion = reader.GetString(6)
            });
        }
        return list;
    }

    public async Task<Dictionary<string, string>> ObtenerConfiguracionAsync()
    {
        var dict = new Dictionary<string, string>();
        const string sql = "SELECT Clave, Valor FROM ConfiguracionSistema;";
        using var cmd = new SqlCommand(sql, _uow.Connection, _uow.Transaction);
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            dict[reader.GetString(0)] = reader.GetString(1);
        return dict;
    }

    public async Task GuardarConfiguracionAsync(string clave, string valor)
    {
        const string sql = @"
            MERGE ConfiguracionSistema AS target
            USING (SELECT @Clave AS Clave, @Valor AS Valor) AS source
            ON (target.Clave = source.Clave)
            WHEN MATCHED THEN UPDATE SET Valor = source.Valor
            WHEN NOT MATCHED THEN INSERT (Clave, Valor) VALUES (source.Clave, source.Valor);";
        using var cmd = new SqlCommand(sql, _uow.Connection, _uow.Transaction);
        cmd.Parameters.Add("@Clave", SqlDbType.NVarChar, 50).Value = clave;
        cmd.Parameters.Add("@Valor", SqlDbType.NVarChar, 200).Value = valor;
        await cmd.ExecuteNonQueryAsync();
    }
}
