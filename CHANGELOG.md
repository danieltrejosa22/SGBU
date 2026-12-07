# Changelog

## [1.0.0] - 2026-11-15
### Added
- Esquema SQL Server 2022 completo con herencia TPH, índices y Stored Procedures transaccionales.
- Capa `SGBU.Data` en ADO.NET puro con `UnitOfWork`, `SqlTransaction`, `SqlParameter` y `SqlDataReader`.
- Autenticación con BCrypt y control de acceso basado en roles (Administrador, Profesor, Estudiante, Administrativo).
- Módulos completos en WPF MVVM estricto: Login, Dashboard Bento/Coral, Catálogo (Libro, Revista, Tesis), Usuarios, Préstamos/Devoluciones, Multas ($50/día, tope $2000), Reportes PDF/Excel, Respaldo/Migración XML y Configuración/Auditoría.
- Suite de pruebas unitarias, integración y E2E con xUnit, Moq y Playwright.
- Documentación técnica, manual de usuario, diccionario de datos, casos de uso UML, ADRs e informe APA.
