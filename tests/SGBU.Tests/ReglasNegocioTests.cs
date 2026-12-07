using SGBU.Domain.Entities;
using SGBU.Services.Services;
using SGBU.Services.Validators;
using Xunit;

namespace SGBU.Tests;

public class ReglasNegocioTests
{
    [Theory]
    [InlineData("9780132350884", true)]
    [InlineData("978-0-13-449416-6", true)]
    [InlineData("1234567890123", false)]
    [InlineData("ISBN-INVALIDO", false)]
    public void ValidarIsbn13_DebeVerificarDigitoDeControl(string isbn, bool esperado)
    {
        Assert.Equal(esperado, ReglasNegocioValidator.EsIsbn13Valido(isbn));
    }

    [Theory]
    [InlineData("estudiante@uh.ac.cr", true)]
    [InlineData("correo_sin_arroba.com", false)]
    public void ValidarEmail_DebeAplicarRegexCorrectamente(string email, bool esperado)
    {
        Assert.Equal(esperado, ReglasNegocioValidator.EsEmailValido(email));
    }

    [Theory]
    [InlineData("EST-202601", true)]
    [InlineData("12", false)]
    public void ValidarDni_DebeAplicarRegexCorrectamente(string dni, bool esperado)
    {
        Assert.Equal(esperado, ReglasNegocioValidator.EsDniValido(dni));
    }

    [Fact]
    public void CalcularMulta_DebeCobrar50PorDiaConTopeDe2000()
    {
        var vencimiento = new DateTime(2026, 10, 1);
        Assert.Equal(0m, ReglasNegocioValidator.CalcularMultaPorRetraso(vencimiento, vencimiento));
        Assert.Equal(500m, ReglasNegocioValidator.CalcularMultaPorRetraso(vencimiento, vencimiento.AddDays(10)));
        Assert.Equal(2000m, ReglasNegocioValidator.CalcularMultaPorRetraso(vencimiento, vencimiento.AddDays(60)));
    }

    [Fact]
    public void BCrypt_DebeGenerarYVerificarHashCorrectamente()
    {
        string pass = "Admin123*";
        string hash = AuthService.HashearPassword(pass);
        Assert.True(BCrypt.Net.BCrypt.Verify(pass, hash));
        Assert.False(BCrypt.Net.BCrypt.Verify("Incorrecta", hash));
    }

    [Fact]
    public void Polimorfismo_RecursosBibliograficos_DebeGenerarDetallesEspecificos()
    {
        RecursoBibliografico libro = new Libro { Editorial = "O'Reilly", NumeroPaginas = 500 };
        RecursoBibliografico revista = new Revista { NumeroEdicion = 12, Periodicidad = "Mensual" };
        RecursoBibliografico tesis = new Tesis { Universidad = "UH", GradoAcademico = "Licenciatura" };

        Assert.Contains("O'Reilly", libro.ObtenerDetalleEspecifico());
        Assert.Contains("#12", revista.ObtenerDetalleEspecifico());
        Assert.Contains("Licenciatura", tesis.ObtenerDetalleEspecifico());
    }

    [Fact]
    public void XmlRoundTrip_DebeExportarEImportarCatalogoSinPerderDatos()
    {
        var service = new ExportacionYRespaldoService();
        var tempFile = Path.GetTempFileName();
        var lista = new List<RecursoBibliografico>
        {
            new Libro { ISBN = "9780132350884", Titulo = "Clean Code", Autor = "Robert C. Martin", Stock = 4, Editorial = "Prentice Hall", NumeroPaginas = 464 }
        };

        service.ExportarCatalogoXml(lista, tempFile);
        var restaurados = service.ImportarCatalogoXml(tempFile);

        Assert.Single(restaurados);
        Assert.Equal("9780132350884", restaurados[0].ISBN);
        Assert.IsType<Libro>(restaurados[0]);
        File.Delete(tempFile);
    }
}
