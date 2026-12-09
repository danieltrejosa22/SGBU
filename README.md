# SGBU — Sistema de Gestión de Biblioteca Universitaria

Aplicación de escritorio hecha en **C# / WPF (.NET 9.0)** con arquitectura **MVVM** para administrar el catálogo, los préstamos, las multas y los usuarios de una biblioteca universitaria.

## Qué hace el sistema

- **Panel principal (Dashboard):** mostrar estadísticas en tiempo real, disponibilidad de material, gráfico de circulación semanal y un módulo de préstamo rápido.
- **Catálogo bibliográfico:** soportar libros, revistas y tesis con búsqueda, paginación y control de inventario.
- **Circulación y multas:** manejar préstamos, devoluciones, renovaciones (máximo 1 por préstamo) y cálculo automático de multas por atraso.
- **Gestión de usuarios y roles:** controlar accesos y límites de préstamo según el rol (Administrador, Profesor, Estudiante y Administrativo), con contraseñas cifradas usando BCrypt.
- **Reportes y respaldos:** exportar catálogo y reportes críticos a **PDF**, **Excel** y **XML**, además de importar desde XML y llevar bitácora de auditoría.
- **Personalización:** cambiar en vivo entre español e inglés, y alternar entre modo claro y oscuro.

## Tecnologías usadas

- **.NET 10.0 / WPF** con patrón **MVVM** (`CommunityToolkit.Mvvm`)
- **SQL Server / LocalDB** (tablas relacionales, índices y procedimientos almacenados)
- **LiveChartsCore** para gráficos en el dashboard
- **QuestPDF** y **EPPlus** para generar PDF y Excel
- **BCrypt.Net** para seguridad de contraseñas

## Cómo correr el proyecto

1. **Base de datos:** abrir SQL Server / Visual Studio y ejecutar el script de base de datos (`Database/01_Datos_Completos_SGBU.sql`) para crear `SGBU_DB`, las tablas, los procedimientos almacenados y los registros iniciales de prueba (usuarios, catálogo, préstamos activos, vencidos, devueltos y multas).
2. **Conexión:** revisar la cadena de conexión en el proyecto de datos para asegurarse de que apunte a tu instancia local de SQL Server.
3. **Ejecución:** abrir la solución en Visual Studio, verificar que `SGBU.UI` esté como proyecto de inicio y presionar **F5**.

## Usuarios de prueba

Todos los usuarios de prueba usan la contraseña `Admin123*`:

| Rol | Correo | Carnet / ID | Escenario / Notas |
| :--- | :--- | :--- | :--- |
| Administrador | `admin@uinnovacion.edu` | `ADMIN-001` | Acceso total y administración del sistema |
| Profesor | `profesor@uinnovacion.edu` | `PROF-001` | Límite de 6 préstamos y 15 días de plazo |
| Profesor | `elena.solano@uinnovacion.edu` | `PROF-002` | Préstamo activo con 1 renovación ya aplicada |
| Estudiante | `estudiante@uinnovacion.edu` | `EST-001` | Préstamo activo y préstamo devuelto en historial |
| Estudiante | `valeria.rojas@uinnovacion.edu` | `EST-002` | Préstamo vencido y multa pendiente (prueba de bloqueo) |
| Estudiante | `sebastian.castro@uinnovacion.edu` | `EST-003` | Multa pagada histórica y reserva activa |
| Administrativo | `administrativo@uinnovacion.edu` | `ADM-001` | Gestión operativa con límite de 4 préstamos y 10 días |
