using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using SGBU.UI.ViewModels;

namespace SGBU.UI.Views;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel, IServiceProvider serviceProvider)
    {
        InitializeComponent();
        DataContext = viewModel;

        viewModel.LogoutSolicitado += () =>
        {
            var login = serviceProvider.GetRequiredService<LoginWindow>();
            login.Show();
            Close();
        };
    }
}
