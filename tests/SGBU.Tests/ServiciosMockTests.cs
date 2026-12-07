using Moq;
using SGBU.Domain.Entities;
using SGBU.Domain.Interfaces;
using SGBU.Services.Services;
using Xunit;

namespace SGBU.Tests;

public class ServiciosMockTests
{
    [Fact]
    public async Task LoginAsync_ConCredencialesValidas_DebeIniciarSesionYRegistrarAuditoria()
    {
        var mockUserRepo = new Mock<IUsuarioRepository>();
        var mockAuditRepo = new Mock<IAuditoriaRepository>();

        mockUserRepo.Setup(r => r.ObtenerPorEmailAsync("admin@uinnovacion.edu"))
            .ReturnsAsync(new Usuario
            {
                Id = 1,
                Email = "admin@uinnovacion.edu",
                NombreCompleto = "Admin",
                RolNombre = "Administrador",
                PasswordHash = AuthService.HashearPassword("Admin123*")
            });

        var auth = new AuthService(mockUserRepo.Object, mockAuditRepo.Object);
        var usuario = await auth.LoginAsync("admin@uinnovacion.edu", "Admin123*");

        Assert.NotNull(auth.UsuarioActual);
        Assert.Equal("Administrador", usuario.RolNombre);
        mockAuditRepo.Verify(a => a.RegistrarAsync(1, "LOGIN", It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task RenovarAsync_CuandoTieneReservaActiva_DebeHacerRollbackYLanzarExcepcion()
    {
        var mockPrestamoRepo = new Mock<IPrestamoRepository>();
        var mockMultaRepo = new Mock<IMultaRepository>();
        var mockAuditRepo = new Mock<IAuditoriaRepository>();
        var mockUow = new Mock<IUnitOfWork>();

        mockPrestamoRepo.Setup(r => r.RenovarPrestamoAsync(10, 7)).ReturnsAsync(false);

        var service = new CirculacionService(mockPrestamoRepo.Object, mockMultaRepo.Object, mockAuditRepo.Object, mockUow.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.RenovarAsync(10, 1));
        mockUow.Verify(u => u.BeginTransaction(), Times.Once);
        mockUow.Verify(u => u.Rollback(), Times.Once);
        mockUow.Verify(u => u.Commit(), Times.Never);
    }
}
