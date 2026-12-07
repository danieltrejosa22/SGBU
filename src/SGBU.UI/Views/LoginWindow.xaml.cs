using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using SGBU.UI.ViewModels;

namespace SGBU.UI.Views;

public partial class LoginWindow : Window
{
    public LoginWindow(LoginViewModel viewModel, IServiceProvider serviceProvider)
    {
        InitializeComponent();
        DataContext = viewModel;

        viewModel.LoginExitoso += _ =>
        {
            var main = serviceProvider.GetRequiredService<MainWindow>();
            main.Show();
            Close();
        };
    }
}
