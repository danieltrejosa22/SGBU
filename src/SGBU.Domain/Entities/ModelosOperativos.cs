namespace SGBU.Domain.Entities;

public class Rol
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int LimitePrestamos { get; set; }
    public int DiasPrestamo { get; set; }
}

public class Usuario
{
    public int Id { get; set; }
    public string CarnetDNI { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public int RolId { get; set; }
    public string RolNombre { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
}

public class Prestamo
{
    public int Id { get; set; }
    public int RecursoId { get; set; }
    public string TituloRecurso { get; set; } = string.Empty;
    public string ISBN { get; set; } = string.Empty;
    public int UsuarioId { get; set; }
    public string NombreUsuario { get; set; } = string.Empty;
    public string CarnetDNI { get; set; } = string.Empty;
    public DateTime FechaPrestamo { get; set; }
    public DateTime FechaVencimiento { get; set; }
    public DateTime? FechaDevolucion { get; set; }
    public int RenovacionesCount { get; set; }
    public string Estado { get; set; } = "Activo";

    public bool EstaProximoAVencer => Estado == "Activo" && (FechaVencimiento - DateTime.Now).TotalDays <= 2;
    public string AlertaVencimiento => FechaVencimiento < DateTime.Now ? "VENCIDO" : (EstaProximoAVencer ? "PRÓXIMO A VENCER" : "En tiempo");
}

public class Multa
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public string NombreUsuario { get; set; } = string.Empty;
    public string CarnetDNI { get; set; } = string.Empty;
    public int PrestamoId { get; set; }
    public int DiasRetraso { get; set; }
    public decimal Monto { get; set; }
    public string Estado { get; set; } = "Pendiente";
    public DateTime FechaGeneracion { get; set; }
    public DateTime? FechaPago { get; set; }
}

public class RegistroAuditoria
{
    public int Id { get; set; }
    public int? UsuarioId { get; set; }
    public string UsuarioNombre { get; set; } = "Sistema";
    public string Accion { get; set; } = string.Empty;
    public string Detalle { get; set; } = string.Empty;
    public DateTime FechaHora { get; set; }
}

public class DashboardEstadisticas
{
    public int TotalRecursos { get; set; }
    public int PrestamosActivos { get; set; }
    public int PrestamosVencidosHoy { get; set; }
    public int UsuariosConMultas { get; set; }
    public decimal TotalMultasPendientes { get; set; }
    public List<TopLibroItem> TopLibros { get; set; } = new();
}

public class TopLibroItem
{
    public string Titulo { get; set; } = string.Empty;
    public string ISBN { get; set; } = string.Empty;
    public int CantidadPrestamos { get; set; }
}
