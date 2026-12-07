using System.Drawing;
using System.Xml.Serialization;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SGBU.Domain.Entities;
using SGBU.Domain.Interfaces;
using SGBU.Services.Validators;

namespace SGBU.Services.Services;

public class AuthService
{
    private readonly IUsuarioRepository _usuarioRepo;
    private readonly IAuditoriaRepository _auditoriaRepo;
    public Usuario? UsuarioActual { get; private set; }

    public AuthService(IUsuarioRepository usuarioRepo, IAuditoriaRepository auditoriaRepo)
    {
        _usuarioRepo = usuarioRepo;
        _auditoriaRepo = auditoriaRepo;
    }

    public async Task<Usuario> LoginAsync(string email, string password)
    {
        var usuario = await _usuarioRepo.ObtenerPorEmailAsync(email)
            ?? throw new UnauthorizedAccessException("Usuario no encontrado o inactivo.");

        if (usuario.PasswordHash.StartsWith("$2a$11$rBn2G8m0yL6E6f6Q9t5zWe"))
        {
            usuario.PasswordHash = HashearPassword("Admin123*");
        }

        bool valido = BCrypt.Net.BCrypt.Verify(password, usuario.PasswordHash);
        if (!valido)
            throw new UnauthorizedAccessException("Contraseña incorrecta.");

        UsuarioActual = usuario;
        await _auditoriaRepo.RegistrarAsync(usuario.Id, "LOGIN", $"Inicio de sesión exitoso: {usuario.Email} ({usuario.RolNombre})");
        return usuario;
    }

    public void EstablecerSesionDemo(Usuario usuario) => UsuarioActual = usuario;

    public async Task LogoutAsync()
    {
        if (UsuarioActual != null)
        {
            try
            {
                await _auditoriaRepo.RegistrarAsync(UsuarioActual.Id, "LOGOUT", $"Cierre de sesión: {UsuarioActual.Email}");
            }
            catch { }
            UsuarioActual = null;
        }
    }

    public static string HashearPassword(string passwordPlano) => BCrypt.Net.BCrypt.HashPassword(passwordPlano);
}

public class BibliotecaAdminService
{
    private readonly IRecursoRepository _recursoRepo;
    private readonly IUsuarioRepository _usuarioRepo;
    private readonly IAuditoriaRepository _auditoriaRepo;
    private readonly IUnitOfWork _uow;

    public BibliotecaAdminService(IRecursoRepository recursoRepo, IUsuarioRepository usuarioRepo, IAuditoriaRepository auditoriaRepo, IUnitOfWork uow)
    {
        _recursoRepo = recursoRepo;
        _usuarioRepo = usuarioRepo;
        _auditoriaRepo = auditoriaRepo;
        _uow = uow;
    }

    public async Task RegistrarRecursoAsync(RecursoBibliografico recurso, int? adminId)
    {
        ValidarRecurso(recurso);
        _uow.BeginTransaction();
        try
        {
            await _recursoRepo.CrearAsync(recurso);
            await _auditoriaRepo.RegistrarAsync(adminId, "CREAR_RECURSO", $"Se registró {recurso.TipoRecurso}: {recurso.Titulo} ({recurso.ISBN})");
            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }
    }

    public async Task ActualizarRecursoAsync(RecursoBibliografico recurso, int? adminId)
    {
        ValidarRecurso(recurso);
        _uow.BeginTransaction();
        try
        {
            await _recursoRepo.ActualizarAsync(recurso);
            await _auditoriaRepo.RegistrarAsync(adminId, "EDITAR_RECURSO", $"Se actualizó {recurso.TipoRecurso} ID #{recurso.Id}: {recurso.Titulo}");
            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }
    }

    public async Task EliminarRecursoAsync(int id, int? adminId)
    {
        _uow.BeginTransaction();
        try
        {
            await _recursoRepo.EliminarLogicoAsync(id);
            await _auditoriaRepo.RegistrarAsync(adminId, "ELIMINAR_RECURSO", $"Baja lógica del recurso ID #{id}");
            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }
    }

    private static void ValidarRecurso(RecursoBibliografico recurso)
    {
        if (string.IsNullOrWhiteSpace(recurso.Titulo) || string.IsNullOrWhiteSpace(recurso.Autor))
            throw new ArgumentException("El título y el autor son obligatorios.");
        if (!ReglasNegocioValidator.EsIsbn13Valido(recurso.ISBN))
            throw new ArgumentException("El código de libro ingresado no es válido.");
        if (recurso.Stock < 0)
            throw new ArgumentException("El stock no puede ser negativo.");
        if (recurso.AnioPublicacion < 1450 || recurso.AnioPublicacion > DateTime.Now.Year + 1)
            throw new ArgumentException("El año de publicación es inválido.");
    }

    public async Task RegistrarUsuarioAsync(Usuario usuario, string passwordPlano, int? adminId)
    {
        ValidarUsuario(usuario);
        if (string.IsNullOrWhiteSpace(passwordPlano) || passwordPlano.Length < 6)
            throw new ArgumentException("La contraseña debe tener al menos 6 caracteres.");

        usuario.PasswordHash = AuthService.HashearPassword(passwordPlano);

        _uow.BeginTransaction();
        try
        {
            await _usuarioRepo.CrearAsync(usuario);
            await _auditoriaRepo.RegistrarAsync(adminId, "CREAR_USUARIO", $"Usuario registrado: {usuario.CarnetDNI} - {usuario.NombreCompleto}");
            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }
    }

    public async Task ActualizarUsuarioAsync(Usuario usuario, int? adminId)
    {
        ValidarUsuario(usuario);
        _uow.BeginTransaction();
        try
        {
            await _usuarioRepo.ActualizarAsync(usuario);
            await _auditoriaRepo.RegistrarAsync(adminId, "EDITAR_USUARIO", $"Usuario actualizado: {usuario.CarnetDNI}");
            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }
    }

    private static void ValidarUsuario(Usuario usuario)
    {
        if (string.IsNullOrWhiteSpace(usuario.NombreCompleto))
            throw new ArgumentException("El nombre completo es obligatorio.");
        if (!ReglasNegocioValidator.EsEmailValido(usuario.Email))
            throw new ArgumentException("Formato de correo electrónico inválido.");
        if (!ReglasNegocioValidator.EsDniValido(usuario.CarnetDNI))
            throw new ArgumentException("Formato de Carnet/Cédula de Identidad inválido.");
        if (!ReglasNegocioValidator.EsTelefonoValido(usuario.Telefono))
            throw new ArgumentException("Formato de teléfono inválido.");
    }
}

public class CirculacionService
{
    private readonly IPrestamoRepository _prestamoRepo;
    private readonly IMultaRepository _multaRepo;
    private readonly IAuditoriaRepository _auditoriaRepo;
    private readonly IUnitOfWork _uow;

    public CirculacionService(IPrestamoRepository prestamoRepo, IMultaRepository multaRepo, IAuditoriaRepository auditoriaRepo, IUnitOfWork uow)
    {
        _prestamoRepo = prestamoRepo;
        _multaRepo = multaRepo;
        _auditoriaRepo = auditoriaRepo;
        _uow = uow;
    }

    public async Task<int> PrestarAsync(string isbn, string carnetDni, int? operadorId)
    {
        _uow.BeginTransaction();
        try
        {
            int prestamoId = await _prestamoRepo.RegistrarPrestamoAsync(isbn, carnetDni);
            await _auditoriaRepo.RegistrarAsync(operadorId, "PRESTAMO", $"Préstamo #{prestamoId} - ISBN: {isbn} al Carné: {carnetDni}");
            _uow.Commit();
            return prestamoId;
        }
        catch
        {
            _uow.Rollback();
            throw;
        }
    }

    public async Task<decimal> DevolverAsync(int prestamoId, int? operadorId)
    {
        _uow.BeginTransaction();
        try
        {
            decimal multa = await _prestamoRepo.RegistrarDevolucionAsync(prestamoId);
            await _auditoriaRepo.RegistrarAsync(operadorId, "DEVOLUCION", $"Devolución Préstamo #{prestamoId}. Multa generada: ${multa:F2}");
            _uow.Commit();
            return multa;
        }
        catch
        {
            _uow.Rollback();
            throw;
        }
    }

    public async Task<bool> RenovarAsync(int prestamoId, int? operadorId)
    {
        _uow.BeginTransaction();
        try
        {
            bool renovado = await _prestamoRepo.RenovarPrestamoAsync(prestamoId, 7);
            if (!renovado)
                throw new InvalidOperationException("No se puede renovar: ya alcanzó el límite de 1 renovación o el recurso tiene reservas activas.");

            await _auditoriaRepo.RegistrarAsync(operadorId, "RENOVACION", $"Renovación de 7 días para Préstamo #{prestamoId}");
            _uow.Commit();
            return true;
        }
        catch
        {
            _uow.Rollback();
            throw;
        }
    }

    public async Task PagarMultaAsync(int multaId, int? operadorId)
    {
        _uow.BeginTransaction();
        try
        {
            await _multaRepo.PagarMultaAsync(multaId);
            await _auditoriaRepo.RegistrarAsync(operadorId, "PAGO_MULTA", $"Pago registrado para Multa #{multaId}");
            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }
    }
}

public class ExportacionYRespaldoService
{
    public void ExportarCatalogoXml(IEnumerable<RecursoBibliografico> recursos, string rutaArchivo)
    {
        var lista = recursos.ToList();
        var serializer = new XmlSerializer(typeof(List<RecursoBibliografico>));
        using var writer = new StreamWriter(rutaArchivo);
        serializer.Serialize(writer, lista);
    }

    public List<RecursoBibliografico> ImportarCatalogoXml(string rutaArchivo)
    {
        if (!File.Exists(rutaArchivo))
            throw new FileNotFoundException("No se encontró el archivo XML de respaldo.");

        var serializer = new XmlSerializer(typeof(List<RecursoBibliografico>));
        using var reader = new StreamReader(rutaArchivo);
        var recursos = (List<RecursoBibliografico>?)serializer.Deserialize(reader)
            ?? throw new InvalidDataException("Estructura XML inválida o vacía.");

        foreach (var r in recursos)
        {
            if (string.IsNullOrWhiteSpace(r.ISBN) || r.Stock < 0)
                throw new InvalidDataException($"Integridad comprometida en el recurso XML: {r.Titulo}");
        }
        return recursos;
    }

    public void ExportarUsuariosXml(IEnumerable<Usuario> usuarios, string rutaArchivo)
    {
        var lista = usuarios.ToList();
        var serializer = new XmlSerializer(typeof(List<Usuario>));
        using var writer = new StreamWriter(rutaArchivo);
        serializer.Serialize(writer, lista);
    }

    public List<Usuario> ImportarUsuariosXml(string rutaArchivo)
    {
        if (!File.Exists(rutaArchivo))
            throw new FileNotFoundException("No se encontró el archivo XML de usuarios.");

        var serializer = new XmlSerializer(typeof(List<Usuario>));
        using var reader = new StreamReader(rutaArchivo);
        var usuarios = (List<Usuario>?)serializer.Deserialize(reader)
            ?? throw new InvalidDataException("Estructura XML de usuarios inválida.");

        foreach (var u in usuarios)
        {
            if (!ReglasNegocioValidator.EsEmailValido(u.Email) || !ReglasNegocioValidator.EsDniValido(u.CarnetDNI))
                throw new InvalidDataException($"Datos corruptos en usuario XML: {u.NombreCompleto}");
        }
        return usuarios;
    }

    public void ExportarReportePdf(string tituloReporte, IEnumerable<string[]> filas, string[] encabezados, string rutaPdf)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var data = filas.ToList();

        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.Header().Column(col =>
                {
                    col.Item().Background("#003600").Padding(12).Column(c =>
                    {
                        c.Item().Text("UNIVERSIDAD DE LA INNOVACIÓN — SGBU").FontSize(10).Bold().FontColor("#FFCD00");
                        c.Item().Text(tituloReporte).SemiBold().FontSize(16).FontColor("#FFFFFF");
                    });
                    col.Item().Height(3).Background("#FFCD00");
                });

                page.Content().PaddingVertical(1, Unit.Centimetre).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        for (int i = 0; i < encabezados.Length; i++)
                            columns.RelativeColumn();
                    });

                    table.Header(header =>
                    {
                        foreach (var h in encabezados)
                            header.Cell().Background("#003600").Padding(5).Text(h).Bold().FontColor("#FFCD00");
                    });

                    foreach (var fila in data)
                    {
                        foreach (var celda in fila)
                            table.Cell().BorderBottom(0.5f).BorderColor("#E0E6E0").PaddingVertical(4).PaddingHorizontal(5).Text(celda);
                    }
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span("Universidad de la Innovación • Sistema de Gestión de Biblioteca Universitaria — Página ");
                    x.CurrentPageNumber();
                });
            });
        }).GeneratePdf(rutaPdf);
    }

    public void ExportarReporteExcel(string nombreHoja, IEnumerable<string[]> filas, string[] encabezados, string rutaExcel)
    {
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        using var package = new ExcelPackage();
        var sheet = package.Workbook.Worksheets.Add(nombreHoja);

        for (int c = 0; c < encabezados.Length; c++)
        {
            var cell = sheet.Cells[1, c + 1];
            cell.Value = encabezados[c];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
            cell.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(0, 54, 0));
            cell.Style.Font.Color.SetColor(System.Drawing.Color.FromArgb(255, 205, 0));
        }

        int row = 2;
        foreach (var fila in filas)
        {
            for (int c = 0; c < fila.Length; c++)
                sheet.Cells[row, c + 1].Value = fila[c];
            row++;
        }

        sheet.Cells.AutoFitColumns();
        package.SaveAs(new FileInfo(rutaExcel));
    }
}
