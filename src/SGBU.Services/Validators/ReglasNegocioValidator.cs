using System.Text.RegularExpressions;

namespace SGBU.Services.Validators;

public static partial class ReglasNegocioValidator
{
    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.IgnoreCase)]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"^[A-Z0-9\-]{2,30}$", RegexOptions.IgnoreCase)]
    private static partial Regex DniCarnetRegex();

    [GeneratedRegex(@"^[\d\-\+\s]{8,20}$")]
    private static partial Regex TelefonoRegex();

    [GeneratedRegex(@"^[A-Z0-9\-]{2,30}$", RegexOptions.IgnoreCase)]
    private static partial Regex CodigoRecursoRegex();

    public static bool EsEmailValido(string email) => !string.IsNullOrWhiteSpace(email) && EmailRegex().IsMatch(email);
    public static bool EsDniValido(string dni) => !string.IsNullOrWhiteSpace(dni) && DniCarnetRegex().IsMatch(dni);
    public static bool EsTelefonoValido(string tel) => !string.IsNullOrWhiteSpace(tel) && TelefonoRegex().IsMatch(tel);

    public static bool EsIsbn13Valido(string codigo) =>
        !string.IsNullOrWhiteSpace(codigo) && CodigoRecursoRegex().IsMatch(codigo.Trim());

    public static decimal CalcularMultaPorRetraso(DateTime fechaVencimiento, DateTime fechaDevolucion, decimal tarifaDiaria = 50m, decimal topeMaximo = 2000m)
    {
        if (fechaDevolucion <= fechaVencimiento) return 0m;
        int dias = (int)(fechaDevolucion.Date - fechaVencimiento.Date).TotalDays;
        if (dias <= 0) return 0m;
        decimal monto = dias * tarifaDiaria;
        return monto > topeMaximo ? topeMaximo : monto;
    }
}
