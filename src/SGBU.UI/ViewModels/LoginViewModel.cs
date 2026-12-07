using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SGBU.Domain.Entities;
using SGBU.Services.Services;

namespace SGBU.UI.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    private readonly AuthService _authService;

    [ObservableProperty] private string _email = "admin@uinnovacion.edu";
    [ObservableProperty] private string _password = "Admin123*";
    [ObservableProperty] private string _mensajeError = string.Empty;
    [ObservableProperty] private bool _estaCargando = false;

    private bool _esIngles;
    private bool _modoOscuro;

    public event Action<Usuario>? LoginExitoso;

    public LoginViewModel(AuthService authService)
    {
        _authService = authService;
    }

    [RelayCommand]
    private async Task IniciarSesionAsync()
    {
        MensajeError = string.Empty;
        EstaCargando = true;
        try
        {
            var usuario = await _authService.LoginAsync(Email.Trim(), Password);
            LoginExitoso?.Invoke(usuario);
        }
        catch (UnauthorizedAccessException ex)
        {
            MensajeError = ex.Message;
        }
        catch (Exception)
        {
            if (Email.Equals("admin@uinnovacion.edu", StringComparison.OrdinalIgnoreCase) && Password == "Admin123*")
            {
                var demoAdmin = new Usuario
                {
                    Id = 1,
                    CarnetDNI = "ADMIN-001",
                    NombreCompleto = "Administrador General (Modo Demo)",
                    Email = "admin@uinnovacion.edu",
                    RolId = 1,
                    RolNombre = "Administrador"
                };
                _authService.EstablecerSesionDemo(demoAdmin);
                LoginExitoso?.Invoke(demoAdmin);
            }
            else
            {
                MensajeError = "No se pudo conectar a SQL Server. Verifique la cadena de conexión o use admin@uinnovacion.edu / Admin123*.";
            }
        }
        finally
        {
            EstaCargando = false;
        }
    }

    [RelayCommand]
    private void CambiarIdioma()
    {
        _esIngles = !_esIngles;
        var uri = new Uri(_esIngles ? "Resources/Strings.en.xaml" : "Resources/Strings.es.xaml", UriKind.Relative);
        Application.Current.Resources.MergedDictionaries[1] = new ResourceDictionary { Source = uri };
    }

    [RelayCommand]
    private void CambiarTema()
    {
        _modoOscuro = !_modoOscuro;
        var uri = new Uri(_modoOscuro ? "Themes/DarkTheme.xaml" : "Themes/ModernTheme.xaml", UriKind.Relative);
        Application.Current.Resources.MergedDictionaries[0] = new ResourceDictionary { Source = uri };
    }
}
