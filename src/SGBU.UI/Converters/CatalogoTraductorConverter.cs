using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace SGBU.UI.Converters;

public class CatalogoTraductorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string texto || string.IsNullOrWhiteSpace(texto))
            return value;

        bool esIngles = Application.Current?.Resources["NavDashboard"]?.ToString() == "Dashboard";
        if (!esIngles)
            return texto;

        return texto switch
        {
            "Libro" => "Book",
            "Revista" => "Magazine",
            "Tesis" => "Thesis",
            _ => texto
                .Replace("Editorial:", "Publisher:")
                .Replace("págs.", "pages")
                .Replace("Edición", "Edition")
                .Replace("Mensual", "Monthly")
                .Replace("Bimestral", "Bimonthly")
                .Replace("Trimestral", "Quarterly")
                .Replace("Maestría", "Master's")
                .Replace("Licenciatura", "Bachelor's")
                .Replace("Doctorado", "PhD")
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
