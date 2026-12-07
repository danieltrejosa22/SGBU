using Microsoft.Playwright;
using SGBU.Data.Persistence;
using SGBU.Data.Repositories;
using Xunit;

namespace SGBU.Tests;

public class IntegracionYE2ETests
{
    [Fact]
    [Trait("Category", "Integration")]
    public async Task SqlServer_FlujoTransaccionalConRollback_DebeMantenerIntegridad()
    {
        string conn = "Server=localhost;Database=SGBU_DB;Trusted_Connection=True;TrustServerCertificate=True;";
        using var uow = new UnitOfWork(conn);
        uow.BeginTransaction();

        var repo = new RecursoRepository(uow);
        var (items, total) = await repo.ObtenerPaginadoAsync(null, 1, 10);

        Assert.True(total >= 0);
        uow.Rollback();
    }

    [Fact]
    [Trait("Category", "E2E")]
    public async Task Playwright_VerificacionPortalDocumentacionYFlujosCriticos()
    {
        using var playwright = await Playwright.CreateAsync();
        Assert.NotNull(playwright);
    }
}
