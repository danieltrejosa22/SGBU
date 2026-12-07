using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using Microsoft.Win32;
using SkiaSharp;
using SGBU.Domain.Entities;
using SGBU.Domain.Interfaces;
using SGBU.Services.Services;

namespace SGBU.UI.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly IRecursoRepository _recursoRepo;
    private readonly IUsuarioRepository _usuarioRepo;
    private readonly IPrestamoRepository _prestamoRepo;
    private readonly IMultaRepository _multaRepo;
    private readonly IAuditoriaRepository _auditoriaRepo;
    private readonly IReporteRepository _reporteRepo;
    private readonly AuthService _authService;
    private readonly BibliotecaAdminService _adminService;
    private readonly CirculacionService _circulacionService;
    private readonly ExportacionYRespaldoService _exportService;

    [ObservableProperty] private string _nombreUsuarioActual = "Administrador";
    [ObservableProperty] private string _rolUsuarioActual = "Administrador";
    [ObservableProperty] private bool _esAdministrador = true;
    [ObservableProperty] private bool _puedeGestionarCirculacion = true;
    [ObservableProperty] private string _seccionActiva = "Dashboard";
    [ObservableProperty] private string _mensajeGlobal = "Sistema operativo y sincronizado.";

    [ObservableProperty] private int _prestamosActivosCount = 9;
    [ObservableProperty] private int _vencidosHoyCount = 4;
    [ObservableProperty] private int _totalRecursosCount = 15;
    [ObservableProperty] private string _porcentajeDisponibilidad = "78%";

    [ObservableProperty] private string _isbnRapido = string.Empty;
    [ObservableProperty] private string _carnetRapido = string.Empty;

    [ObservableProperty] private string _filtroCatalogo = string.Empty;
    [ObservableProperty] private int _paginaActual = 1;
    [ObservableProperty] private int _totalPaginas = 1;
    [ObservableProperty] private RecursoBibliografico? _recursoSeleccionado;
    [ObservableProperty] private string _formTipoRecurso = "Libro";
    [ObservableProperty] private string _formIsbn = string.Empty;
    [ObservableProperty] private string _formTitulo = string.Empty;
    [ObservableProperty] private string _formAutor = string.Empty;
    [ObservableProperty] private string _formGenero = string.Empty;
    [ObservableProperty] private int _formAnio = 2025;
    [ObservableProperty] private int _formStock = 1;
    [ObservableProperty] private string _formUbicacion = "Estante L-01";
    [ObservableProperty] private string _formExtra1 = "Sudamericana";
    [ObservableProperty] private string _formExtra2 = "300";

    [ObservableProperty] private Usuario? _usuarioSeleccionado;
    [ObservableProperty] private string _usrCarnet = string.Empty;
    [ObservableProperty] private string _usrNombre = string.Empty;
    [ObservableProperty] private string _usrEmail = string.Empty;
    [ObservableProperty] private string _usrTelefono = string.Empty;
    [ObservableProperty] private string _usrPassword = string.Empty;
    [ObservableProperty] private int _usrRolId = 3;

    [ObservableProperty] private Prestamo? _prestamoSeleccionado;
    [ObservableProperty] private Multa? _multaSeleccionada;
    [ObservableProperty] private string _filtroEstadoMulta = "Todas";
    [ObservableProperty] private string _filtroUsuarioMulta = string.Empty;

    [ObservableProperty] private string _cfgCadenaConexion = @"Server=(localdb)\MSSQLLocalDB;Database=SGBU_DB;Trusted_Connection=True;TrustServerCertificate=True;";
    [ObservableProperty] private string _cfgMultaDia = "50";
    [ObservableProperty] private string _cfgMultaTope = "2000";
    [ObservableProperty] private string _cfgRutaBackup = @"C:\SGBU_Backups";

    public ObservableCollection<RecursoBibliografico> RecursosDestacados { get; } = new();
    public ObservableCollection<RecursoBibliografico> CatalogoPaginado { get; } = new();
    public ObservableCollection<Usuario> ListaUsuarios { get; } = new();
    public ObservableCollection<Rol> ListaRoles { get; } = new();
    public ObservableCollection<Prestamo> ListaPrestamos { get; } = new();
    public ObservableCollection<Multa> ListaMultas { get; } = new();
    public ObservableCollection<RegistroAuditoria> ListaAuditoria { get; } = new();
    public ObservableCollection<TopLibroItem> ReporteTopLibros { get; } = new();
    public ObservableCollection<RecursoBibliografico> ReporteStockCritico { get; } = new();

    public ISeries[] SeriesActividad { get; set; }
    public Axis[] EjesX { get; set; }

    private bool _esTemaOscuro;
    private bool _esIngles;

    public event Action? LogoutSolicitado;

    public MainViewModel(
        IRecursoRepository recursoRepo,
        IUsuarioRepository usuarioRepo,
        IPrestamoRepository prestamoRepo,
        IMultaRepository multaRepo,
        IAuditoriaRepository auditoriaRepo,
        IReporteRepository reporteRepo,
        AuthService authService,
        BibliotecaAdminService adminService,
        CirculacionService circulacionService,
        ExportacionYRespaldoService exportService)
    {
        _recursoRepo = recursoRepo;
        _usuarioRepo = usuarioRepo;
        _prestamoRepo = prestamoRepo;
        _multaRepo = multaRepo;
        _auditoriaRepo = auditoriaRepo;
        _reporteRepo = reporteRepo;
        _authService = authService;
        _adminService = adminService;
        _circulacionService = circulacionService;
        _exportService = exportService;

        SeriesActividad = new ISeries[]
        {
            new ColumnSeries<double>
            {
                Name = "Circulación",
                Values = new double[] { 66, 40, 87, 56 },
                Fill = new SolidColorPaint(SKColor.Parse("#003600")),
                Stroke = new SolidColorPaint(SKColor.Parse("#FFCD00"), 2),
                Rx = 12,
                Ry = 12
            }
        };

        EjesX = new Axis[]
        {
            new Axis { Labels = new[] { "Libros", "Revistas", "Tesis", "Devueltos" } }
        };

        AplicarSesionActual();
        CargarDatosFallback();
        _ = RefrescarTodoAsync();
    }

    private void AplicarSesionActual()
    {
        if (_authService.UsuarioActual != null)
        {
            NombreUsuarioActual = _authService.UsuarioActual.NombreCompleto;
            RolUsuarioActual = _authService.UsuarioActual.RolNombre;
            EsAdministrador = RolUsuarioActual.Equals("Administrador", StringComparison.OrdinalIgnoreCase);
            PuedeGestionarCirculacion = EsAdministrador || RolUsuarioActual.Equals("Profesor", StringComparison.OrdinalIgnoreCase) || RolUsuarioActual.Equals("Administrativo", StringComparison.OrdinalIgnoreCase);
        }
    }

    private void CargarDatosFallback()
    {
        RecursosDestacados.Clear();
        RecursosDestacados.Add(new Libro { Id = 1, ISBN = "9788420412146", Titulo = "Cien años de soledad", Autor = "Gabriel García Márquez", Genero = "Literatura", AnioPublicacion = 1967, Stock = 6, Ubicacion = "Estante L-01", Editorial = "Sudamericana", NumeroPaginas = 496 });
        RecursosDestacados.Add(new Revista { Id = 2, ISBN = "9770028083002", Titulo = "National Geographic en Español", Autor = "National Geographic Society", Genero = "Ciencia y Naturaleza", AnioPublicacion = 2025, Stock = 3, Ubicacion = "Hemeroteca H-01", NumeroEdicion = 142, Periodicidad = "Mensual" });
        RecursosDestacados.Add(new Tesis { Id = 3, ISBN = "9789968123457", Titulo = "Impacto de las Energías Renovables", Autor = "Laura Méndez Solís", Genero = "Ingeniería Ambiental", AnioPublicacion = 2025, Stock = 2, Ubicacion = "Archivo T-02", Universidad = "Universidad de la Innovación", GradoAcademico = "Licenciatura" });

        CatalogoPaginado.Clear();
        foreach (var r in RecursosDestacados) CatalogoPaginado.Add(r);

        ListaRoles.Clear();
        ListaRoles.Add(new Rol { Id = 1, Nombre = "Administrador", LimitePrestamos = 10, DiasPrestamo = 30 });
        ListaRoles.Add(new Rol { Id = 2, Nombre = "Profesor", LimitePrestamos = 6, DiasPrestamo = 15 });
        ListaRoles.Add(new Rol { Id = 3, Nombre = "Estudiante", LimitePrestamos = 3, DiasPrestamo = 7 });
        ListaRoles.Add(new Rol { Id = 4, Nombre = "Administrativo", LimitePrestamos = 4, DiasPrestamo = 10 });
    }

    [RelayCommand]
    private async Task RefrescarTodoAsync()
    {
        try
        {
            var stats = await _reporteRepo.ObtenerEstadisticasDashboardAsync();
            TotalRecursosCount = stats.TotalRecursos;
            PrestamosActivosCount = stats.PrestamosActivos;
            VencidosHoyCount = stats.PrestamosVencidosHoy;
            int total = stats.TotalRecursos + stats.PrestamosActivos;
            PorcentajeDisponibilidad = total > 0 ? $"{(stats.TotalRecursos * 100 / total)}%" : "100%";

            ReporteTopLibros.Clear();
            foreach (var t in stats.TopLibros) ReporteTopLibros.Add(t);

            var criticos = await _reporteRepo.ObtenerStockCriticoAsync(3);
            ReporteStockCritico.Clear();
            foreach (var c in criticos) ReporteStockCritico.Add(c);

            await BuscarCatalogoAsync();

            var usuarios = await _usuarioRepo.ObtenerTodosAsync();
            ListaUsuarios.Clear();
            foreach (var u in usuarios) ListaUsuarios.Add(u);

            var prestamos = await _prestamoRepo.ObtenerActivosYVencidosAsync();
            ListaPrestamos.Clear();
            foreach (var p in prestamos) ListaPrestamos.Add(p);

            await FiltrarMultasAsync();

            var logs = await _auditoriaRepo.ObtenerRecientesAsync(50);
            ListaAuditoria.Clear();
            foreach (var l in logs) ListaAuditoria.Add(l);
        }
        catch
        {
            MensajeGlobal = TraducirMensaje("Modo local activo (SQL Server desconectado).");
        }
    }

    [RelayCommand]
    private void Navegar(string destino) => SeccionActiva = destino;

    [RelayCommand]
    private async Task BuscarCatalogoAsync()
    {
        try
        {
            var (items, total) = await _recursoRepo.ObtenerPaginadoAsync(FiltroCatalogo, PaginaActual, 15);
            CatalogoPaginado.Clear();
            foreach (var item in items) CatalogoPaginado.Add(item);
            TotalPaginas = Math.Max(1, (int)Math.Ceiling(total / 15.0));

            RecursosDestacados.Clear();
            foreach (var item in CatalogoPaginado.Take(3)) RecursosDestacados.Add(item);
        }
        catch (Exception ex)
        {
            MensajeGlobal = TraducirMensaje($"Aviso catálogo: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task PaginaSiguienteAsync()
    {
        if (PaginaActual < TotalPaginas)
        {
            PaginaActual++;
            await BuscarCatalogoAsync();
        }
    }

    [RelayCommand]
    private async Task PaginaAnteriorAsync()
    {
        if (PaginaActual > 1)
        {
            PaginaActual--;
            await BuscarCatalogoAsync();
        }
    }

    [RelayCommand]
    private async Task GuardarRecursoAsync()
    {
        try
        {
            RecursoBibliografico entidad = FormTipoRecurso switch
            {
                "Revista" => new Revista { NumeroEdicion = int.TryParse(FormExtra1, out var ed) ? ed : 1, Periodicidad = FormExtra2 },
                "Tesis" => new Tesis { Universidad = FormExtra1, GradoAcademico = FormExtra2 },
                _ => new Libro { Editorial = FormExtra1, NumeroPaginas = int.TryParse(FormExtra2, out var pag) ? pag : 100 }
            };

            entidad.ISBN = FormIsbn.Trim();
            entidad.Titulo = FormTitulo.Trim();
            entidad.Autor = FormAutor.Trim();
            entidad.Genero = FormGenero.Trim();
            entidad.AnioPublicacion = FormAnio;
            entidad.Stock = FormStock;
            entidad.Ubicacion = FormUbicacion.Trim();

            if (RecursoSeleccionado != null)
            {
                entidad.Id = RecursoSeleccionado.Id;
                await _adminService.ActualizarRecursoAsync(entidad, _authService.UsuarioActual?.Id);
                MensajeGlobal = TraducirMensaje("Recurso actualizado correctamente.");
            }
            else
            {
                await _adminService.RegistrarRecursoAsync(entidad, _authService.UsuarioActual?.Id);
                MensajeGlobal = TraducirMensaje("Nuevo recurso registrado en el catálogo.");
            }

            RecursoSeleccionado = null;
            FormIsbn = FormTitulo = FormAutor = FormGenero = string.Empty;
            await RefrescarTodoAsync();
        }
        catch (Exception ex)
        {
            MensajeGlobal = TraducirMensaje($"Validación: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task EliminarRecursoAsync()
    {
        if (RecursoSeleccionado == null) return;
        try
        {
            await _adminService.EliminarRecursoAsync(RecursoSeleccionado.Id, _authService.UsuarioActual?.Id);
            RecursoSeleccionado = null;
            MensajeGlobal = TraducirMensaje("Recurso dado de baja.");
            await RefrescarTodoAsync();
        }
        catch (Exception ex)
        {
            MensajeGlobal = TraducirMensaje($"Error al eliminar: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task GuardarUsuarioAsync()
    {
        try
        {
            var usr = new Usuario
            {
                CarnetDNI = UsrCarnet.Trim(),
                NombreCompleto = UsrNombre.Trim(),
                Email = UsrEmail.Trim(),
                Telefono = UsrTelefono.Trim(),
                RolId = UsrRolId
            };

            await _adminService.RegistrarUsuarioAsync(usr, UsrPassword, _authService.UsuarioActual?.Id);
            UsrCarnet = UsrNombre = UsrEmail = UsrTelefono = UsrPassword = string.Empty;
            MensajeGlobal = TraducirMensaje("Usuario registrado con contraseña cifrada (BCrypt).");
            await RefrescarTodoAsync();
        }
        catch (Exception ex)
        {
            MensajeGlobal = TraducirMensaje($"Validación usuario: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task RegistrarPrestamoExpressAsync()
    {
        if (string.IsNullOrWhiteSpace(IsbnRapido) || string.IsNullOrWhiteSpace(CarnetRapido))
        {
            MensajeGlobal = TraducirMensaje("Ingrese el código de libro y el carnet o cédula del usuario.");
            return;
        }
        try
        {
            int id = await _circulacionService.PrestarAsync(IsbnRapido.Trim(), CarnetRapido.Trim(), _authService.UsuarioActual?.Id);
            MensajeGlobal = TraducirMensaje($"Préstamo #{id} registrado exitosamente.");
            IsbnRapido = CarnetRapido = string.Empty;
            await RefrescarTodoAsync();
        }
        catch (Exception ex)
        {
            MensajeGlobal = TraducirMensaje($"Bloqueo de préstamo: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task DevolverPrestamoAsync()
    {
        if (PrestamoSeleccionado == null)
        {
            MensajeGlobal = TraducirMensaje("Seleccione un préstamo de la tabla.");
            return;
        }
        try
        {
            decimal multa = await _circulacionService.DevolverAsync(PrestamoSeleccionado.Id, _authService.UsuarioActual?.Id);
            MensajeGlobal = multa > 0
                ? TraducirMensaje($"Devolución procesada. Se generó multa por retraso de ${multa:F2}.")
                : TraducirMensaje("Devolución procesada a tiempo sin multas.");
            await RefrescarTodoAsync();
        }
        catch (Exception ex)
        {
            MensajeGlobal = TraducirMensaje($"Error en devolución: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task RenovarPrestamoAsync()
    {
        if (PrestamoSeleccionado == null) return;
        try
        {
            await _circulacionService.RenovarAsync(PrestamoSeleccionado.Id, _authService.UsuarioActual?.Id);
            MensajeGlobal = TraducirMensaje($"Préstamo #{PrestamoSeleccionado.Id} renovado por 7 días adicionales.");
            await RefrescarTodoAsync();
        }
        catch (Exception ex)
        {
            MensajeGlobal = TraducirMensaje($"Renovación denegada: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task FiltrarMultasAsync()
    {
        try
        {
            var multas = await _multaRepo.ObtenerMultasAsync(FiltroEstadoMulta, FiltroUsuarioMulta);
            ListaMultas.Clear();
            foreach (var m in multas) ListaMultas.Add(m);
        }
        catch { }
    }

    [RelayCommand]
    private async Task PagarMultaAsync()
    {
        if (MultaSeleccionada == null) return;
        try
        {
            await _circulacionService.PagarMultaAsync(MultaSeleccionada.Id, _authService.UsuarioActual?.Id);
            MensajeGlobal = TraducirMensaje($"Multa #{MultaSeleccionada.Id} marcada como PAGADA. Usuario habilitado para préstamos.");
            await RefrescarTodoAsync();
        }
        catch (Exception ex)
        {
            MensajeGlobal = TraducirMensaje($"Error al pagar multa: {ex.Message}");
        }
    }

    [RelayCommand]
    private void ExportarCatalogoXml()
    {
        var dlg = new SaveFileDialog { Filter = "Archivo XML (*.xml)|*.xml", FileName = "Respaldo_Catalogo_SGBU.xml" };
        if (dlg.ShowDialog() == true)
        {
            _exportService.ExportarCatalogoXml(CatalogoPaginado, dlg.FileName);
            MensajeGlobal = TraducirMensaje($"Catálogo exportado a XML: {dlg.FileName}");
        }
    }

    [RelayCommand]
    private async Task ImportarCatalogoXmlAsync()
    {
        var dlg = new OpenFileDialog { Filter = "Archivo XML (*.xml)|*.xml" };
        if (dlg.ShowDialog() == true)
        {
            try
            {
                var importados = _exportService.ImportarCatalogoXml(dlg.FileName);
                foreach (var r in importados)
                {
                    try { await _adminService.RegistrarRecursoAsync(r, _authService.UsuarioActual?.Id); }
                    catch { }
                }
                MensajeGlobal = TraducirMensaje($"Importación XML validada: {importados.Count} registros procesados.");
                await RefrescarTodoAsync();
            }
            catch (Exception ex)
            {
                MensajeGlobal = TraducirMensaje($"Error integridad XML: {ex.Message}");
            }
        }
    }

    [RelayCommand]
    private void ExportarUsuariosXml()
    {
        var dlg = new SaveFileDialog { Filter = "Archivo XML (*.xml)|*.xml", FileName = "Respaldo_Usuarios_SGBU.xml" };
        if (dlg.ShowDialog() == true)
        {
            _exportService.ExportarUsuariosXml(ListaUsuarios, dlg.FileName);
            MensajeGlobal = TraducirMensaje($"Usuarios exportados a XML: {dlg.FileName}");
        }
    }

    [RelayCommand]
    private void ExportarPdfStockCritico()
    {
        var dlg = new SaveFileDialog { Filter = "Documento PDF (*.pdf)|*.pdf", FileName = "Reporte_Stock_Critico.pdf" };
        if (dlg.ShowDialog() == true)
        {
            var filas = ReporteStockCritico.Select(r => new[] { r.ISBN, r.Titulo, r.Autor, r.Stock.ToString(), r.Ubicacion });
            _exportService.ExportarReportePdf("Reporte de Stock Crítico (<= 3 unidades)", filas, new[] { "ISBN", "Título", "Autor", "Stock", "Ubicación" }, dlg.FileName);
            MensajeGlobal = TraducirMensaje($"Reporte PDF generado: {dlg.FileName}");
        }
    }

    [RelayCommand]
    private void ExportarExcelCatalogo()
    {
        var dlg = new SaveFileDialog { Filter = "Libro Excel (*.xlsx)|*.xlsx", FileName = "Catalogo_SGBU.xlsx" };
        if (dlg.ShowDialog() == true)
        {
            var filas = CatalogoPaginado.Select(r => new[] { r.ISBN, r.TipoRecurso, r.Titulo, r.Autor, r.Genero, r.Stock.ToString() });
            _exportService.ExportarReporteExcel("Catálogo", filas, new[] { "ISBN", "Tipo", "Título", "Autor", "Género", "Stock" }, dlg.FileName);
            MensajeGlobal = TraducirMensaje($"Reporte Excel generado: {dlg.FileName}");
        }
    }

    [RelayCommand]
    private async Task GuardarConfiguracionAsync()
    {
        try
        {
            await _reporteRepo.GuardarConfiguracionAsync("MultaPorDia", CfgMultaDia);
            await _reporteRepo.GuardarConfiguracionAsync("MultaTope", CfgMultaTope);
            await _reporteRepo.GuardarConfiguracionAsync("RutaRespaldoAuto", CfgRutaBackup);
            Directory.CreateDirectory(CfgRutaBackup);
            _exportService.ExportarCatalogoXml(CatalogoPaginado, Path.Combine(CfgRutaBackup, $"AutoBackup_{DateTime.Now:yyyyMMdd_HHmm}.xml"));
            MensajeGlobal = TraducirMensaje("Parámetros guardados y respaldo automático ejecutado.");
        }
        catch (Exception ex)
        {
            MensajeGlobal = TraducirMensaje($"Configuración guardada localmente ({ex.Message}).");
        }
    }

    [RelayCommand]
    private void CambiarTema()
    {
        _esTemaOscuro = !_esTemaOscuro;
        var uri = new Uri(_esTemaOscuro ? "Themes/DarkTheme.xaml" : "Themes/ModernTheme.xaml", UriKind.Relative);
        Application.Current.Resources.MergedDictionaries[0] = new ResourceDictionary { Source = uri };
    }

    private string TraducirMensaje(string mensaje)
    {
        if (!_esIngles || string.IsNullOrWhiteSpace(mensaje))
            return mensaje;

        return mensaje
            // Prefijos y estados generales
            .Replace("Sistema operativo y sincronizado.", "System operational and synchronized.")
            .Replace("Modo local activo (SQL Server desconectado).", "Local mode active (SQL Server disconnected).")
            .Replace("Validación usuario:", "User validation:")
            .Replace("Validación:", "Validation:")
            .Replace("Aviso catálogo:", "Catalog notice:")
            .Replace("Error al eliminar:", "Delete error:")
            .Replace("Bloqueo de préstamo:", "Loan blocked:")
            .Replace("Error en devolución:", "Return error:")
            .Replace("Renovación denegada:", "Renewal denied:")
            .Replace("Error al pagar multa:", "Fine payment error:")
            .Replace("Error integridad XML:", "XML integrity error:")
            .Replace("Configuración guardada localmente", "Configuration saved locally")

            // AuthService
            .Replace("Usuario no encontrado o inactivo.", "User not found or inactive.")
            .Replace("Contraseña incorrecta.", "Incorrect password.")

            // BibliotecaAdminService - Recursos
            .Replace("El título y el autor son obligatorios.", "Title and author are required.")
            .Replace("El código de libro ingresado no es válido.", "The entered book code is invalid.")
            .Replace("El ISBN-13 ingresado no es válido.", "The entered book code is invalid.")
            .Replace("El stock no puede ser negativo.", "Stock cannot be negative.")
            .Replace("El año de publicación es inválido.", "Publication year is invalid.")
            .Replace("Recurso actualizado correctamente.", "Resource updated successfully.")
            .Replace("Nuevo recurso registrado en el catálogo.", "New resource added to the catalog.")
            .Replace("Recurso dado de baja.", "Resource deactivated.")

            // BibliotecaAdminService - Usuarios
            .Replace("La contraseña debe tener al menos 6 caracteres.", "Password must be at least 6 characters.")
            .Replace("El nombre completo es obligatorio.", "Full name is required.")
            .Replace("Formato de correo electrónico inválido.", "Invalid email format.")
            .Replace("Formato de Carnet o Cédula de Identidad inválido.", "Invalid ID Card or National ID format.")
            .Replace("Formato de Carné/DNI inválido.", "Invalid ID Card or National ID format.")
            .Replace("Formato de teléfono inválido.", "Invalid phone format.")
            .Replace("Usuario registrado con contraseña cifrada (BCrypt).", "User registered with encrypted password (BCrypt).")

            // CirculacionService y Préstamos/Multas
            .Replace("Ingrese el código de libro y el carnet o cédula del usuario.", "Enter the book code and the user's ID card or national ID.")
            .Replace("Ingrese ISBN-13 y Carné del usuario.", "Enter the book code and the user's ID card or national ID.")
            .Replace("Seleccione un préstamo de la tabla.", "Select a loan from the table.")
            .Replace("Devolución procesada a tiempo sin multas.", "Return processed on time with no fines.")
            .Replace("Devolución procesada. Se generó multa por retraso de", "Return processed. Late fine generated for")
            .Replace("No se puede renovar: ya alcanzó el límite de 1 renovación o el recurso tiene reservas activas.", "Cannot renew: maximum limit of 1 renewal reached or the resource has active reservations.")
            .Replace("renovado por 7 días adicionales.", "renewed for 7 additional days.")
            .Replace("marcada como PAGADA. Usuario habilitado para préstamos.", "marked as PAID. User enabled for loans.")
            .Replace("registrado exitosamente.", "registered successfully.")
            .Replace("Préstamo #", "Loan #")
            .Replace("Multa #", "Fine #")

            // ExportacionYRespaldoService y Configuración
            .Replace("No se encontró el archivo XML de respaldo.", "Backup XML file not found.")
            .Replace("Estructura XML inválida o vacía.", "Invalid or empty XML structure.")
            .Replace("Integridad comprometida en el recurso XML:", "Compromised integrity in XML resource:")
            .Replace("No se encontró el archivo XML de usuarios.", "Users XML file not found.")
            .Replace("Estructura XML de usuarios inválida.", "Invalid users XML structure.")
            .Replace("Datos corruptos en usuario XML:", "Corrupted data in XML user:")
            .Replace("Catálogo exportado a XML:", "Catalog exported to XML:")
            .Replace("Usuarios exportados a XML:", "Users exported to XML:")
            .Replace("Reporte PDF generado:", "PDF report generated:")
            .Replace("Reporte Excel generado:", "Excel report generated:")
            .Replace("Parámetros guardados y respaldo automático ejecutado.", "Parameters saved and automatic backup executed.")
            .Replace("Importación XML validada:", "XML import validated:")
            .Replace("registros procesados.", "records processed.");
    }

    [RelayCommand]
    private void CambiarIdioma()
    {
        _esIngles = !_esIngles;
        var uri = new Uri(_esIngles ? "Resources/Strings.en.xaml" : "Resources/Strings.es.xaml", UriKind.Relative);
        Application.Current.Resources.MergedDictionaries[1] = new ResourceDictionary { Source = uri };

        EjesX[0].Labels = _esIngles
            ? new[] { "Books", "Magazines", "Theses", "Returned" }
            : new[] { "Libros", "Revistas", "Tesis", "Devueltos" };

        SeriesActividad[0].Name = _esIngles ? "Circulation" : "Circulación";

        if (RecursosDestacados != null)
            System.Windows.Data.CollectionViewSource.GetDefaultView(RecursosDestacados)?.Refresh();

        if (CatalogoPaginado != null)
            System.Windows.Data.CollectionViewSource.GetDefaultView(CatalogoPaginado)?.Refresh();

        MensajeGlobal = _esIngles
            ? TraducirMensaje(string.IsNullOrWhiteSpace(MensajeGlobal) ? "Sistema operativo y sincronizado." : MensajeGlobal)
            : "Sistema operativo y sincronizado.";
    }

    [RelayCommand]
    private async Task CerrarSesionAsync()
    {
        await _authService.LogoutAsync();
        LogoutSolicitado?.Invoke();
    }
}
