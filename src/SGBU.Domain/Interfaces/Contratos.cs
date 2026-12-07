using SGBU.Domain.Entities;

namespace SGBU.Domain.Interfaces;

public interface IUnitOfWork : IDisposable
{
    void BeginTransaction();
    void Commit();
    void Rollback();
}

public interface IRecursoRepository
{
    Task<(IEnumerable<RecursoBibliografico> Items, int TotalRegistros)> ObtenerPaginadoAsync(string? filtro, int pagina, int tamanoPagina);
    Task<IEnumerable<RecursoBibliografico>> ObtenerTodosAsync();
    Task<int> CrearAsync(RecursoBibliografico recurso);
    Task ActualizarAsync(RecursoBibliografico recurso);
    Task EliminarLogicoAsync(int id);
}

public interface IUsuarioRepository
{
    Task<Usuario?> ObtenerPorEmailAsync(string email);
    Task<IEnumerable<Usuario>> ObtenerTodosAsync();
    Task<IEnumerable<Rol>> ObtenerRolesAsync();
    Task<int> CrearAsync(Usuario usuario);
    Task ActualizarAsync(Usuario usuario);
    Task EliminarLogicoAsync(int id);
}

public interface IPrestamoRepository
{
    Task<IEnumerable<Prestamo>> ObtenerActivosYVencidosAsync();
    Task<IEnumerable<Prestamo>> ObtenerVencidosHoyAsync();
    Task<int> RegistrarPrestamoAsync(string isbn, string carnetDni);
    Task<decimal> RegistrarDevolucionAsync(int prestamoId);
    Task<bool> RenovarPrestamoAsync(int prestamoId, int diasExtra);
}

public interface IMultaRepository
{
    Task<IEnumerable<Multa>> ObtenerMultasAsync(string? estado = null, string? filtroUsuario = null);
    Task PagarMultaAsync(int multaId);
}

public interface IAuditoriaRepository
{
    Task RegistrarAsync(int? usuarioId, string accion, string detalle);
    Task<IEnumerable<RegistroAuditoria>> ObtenerRecientesAsync(int top = 100);
}

public interface IReporteRepository
{
    Task<DashboardEstadisticas> ObtenerEstadisticasDashboardAsync();
    Task<IEnumerable<RecursoBibliografico>> ObtenerStockCriticoAsync(int umbral = 3);
    Task<Dictionary<string, string>> ObtenerConfiguracionAsync();
    Task GuardarConfiguracionAsync(string clave, string valor);
}
