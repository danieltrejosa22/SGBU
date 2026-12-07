using System.IO;
using System.Text.Json;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using SGBU.Data.Persistence;
using SGBU.Data.Repositories;
using SGBU.Domain.Interfaces;
using SGBU.Services.Services;
using SGBU.UI.ViewModels;
using SGBU.UI.Views;

namespace SGBU.UI;

public partial class App : Application
{
    private readonly ServiceProvider _serviceProvider;

    public App()
    {
        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        string connString = "Server=localhost;Database=SGBU_DB;Trusted_Connection=True;TrustServerCertificate=True;";
        if (File.Exists("appsettings.json"))
        {
            using var doc = JsonDocument.Parse(File.ReadAllText("appsettings.json"));
            if (doc.RootElement.TryGetProperty("ConnectionStrings", out var cs) &&
                cs.TryGetProperty("DefaultConnection", out var dc))
            {
                connString = dc.GetString() ?? connString;
            }
        }

        // Persistencia ADO.NET
        services.AddSingleton<IUnitOfWork>(_ => new UnitOfWork(connString));
        services.AddTransient<IRecursoRepository, RecursoRepository>();
        services.AddTransient<IUsuarioRepository, UsuarioRepository>();
        services.AddTransient<IPrestamoRepository, PrestamoRepository>();
        services.AddTransient<IMultaRepository, MultaRepository>();
        services.AddTransient<IAuditoriaRepository, AuditoriaRepository>();
        services.AddTransient<IReporteRepository, ReporteRepository>();

        // Servicios de Dominio
        services.AddSingleton<AuthService>();
        services.AddTransient<BibliotecaAdminService>();
        services.AddTransient<CirculacionService>();
        services.AddSingleton<ExportacionYRespaldoService>();

        // ViewModels y Vistas
        services.AddTransient<LoginViewModel>();
        services.AddTransient<LoginWindow>();
        services.AddTransient<MainViewModel>();
        services.AddTransient<MainWindow>();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var loginWindow = _serviceProvider.GetRequiredService<LoginWindow>();
        loginWindow.Show();
    }
}
