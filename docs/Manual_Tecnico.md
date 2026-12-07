# Manual Técnico — SGBU (.NET 10)

## 1. Arquitectura de Capas (Clean Architecture)
- **SGBU.Domain:** Entidades puras (`RecursoBibliografico`, `Libro`, `Revista`, `Tesis`, `Usuario`, `Prestamo`, `Multa`, `RegistroAuditoria`) e interfaces de repositorio (`IRecursoRepository`, `IUnitOfWork`, etc.). No tiene dependencias externas.
- **SGBU.Data:** Implementación de persistencia en ADO.NET puro (`Microsoft.Data.SqlClient`). Gestiona transacciones explícitas con `UnitOfWork` y mapeo rápido con `SqlDataReader`.
- **SGBU.Services:** Lógica de negocio, validadores matemáticos (ISBN-13) y de expresiones regulares (`[GeneratedRegex]`), cifrado `BCrypt`, exportación/importación XML (`XmlSerializer`), generación de PDF (`QuestPDF`) y hojas de cálculo (`EPPlus`).
- **SGBU.UI:** Aplicación WPF con MVVM estricto (`CommunityToolkit.Mvvm`), inyección de dependencias (`Microsoft.Extensions.DependencyInjection`), visualización gráfica (`LiveCharts2`) y diccionarios dinámicos de temas e idiomas.

## 2. Seguridad Implementada
1. **Cifrado de Contraseñas:** Hash con sal aleatoria mediante `BCrypt.Net-Next`.
2. **Prevención de Inyección SQL:** 100% de consultas ejecutadas mediante `SqlParameter` tipados y Stored Procedures.
3. **Control de Acceso Basado en Roles (RBAC):** Restricción dinámica de módulos administrativos según el rol autenticado.
