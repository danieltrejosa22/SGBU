# Diccionario de Datos — Base de Datos `SGBU_DB`

| Tabla | Columna | Tipo de Dato | Restricción | Descripción |
| :--- | :--- | :--- | :--- | :--- |
| **Roles** | `Id` | `INT IDENTITY` | `PK` | Identificador único del rol. |
| **Roles** | `Nombre` | `NVARCHAR(50)` | `UNIQUE, NOT NULL` | Administrador, Profesor, Estudiante, Administrativo. |
| **Roles** | `LimitePrestamos` | `INT` | `NOT NULL` | Máximo de préstamos simultáneos permitidos. |
| **Usuarios** | `Id` | `INT IDENTITY` | `PK` | Identificador único del usuario. |
| **Usuarios** | `CarnetDNI` | `NVARCHAR(25)` | `UNIQUE, NOT NULL` | Carné universitario o cédula. |
| **Usuarios** | `PasswordHash` | `NVARCHAR(255)` | `NOT NULL` | Contraseña cifrada con BCrypt. |
| **RecursosBibliograficos** | `TipoRecurso` | `NVARCHAR(20)` | `CHECK` | Discriminador de herencia: `Libro`, `Revista`, `Tesis`. |
| **RecursosBibliograficos** | `ISBN` | `NVARCHAR(20)` | `UNIQUE, NOT NULL` | Código estándar internacional de 13 dígitos. |
| **RecursosBibliograficos** | `Stock` | `INT` | `CHECK (Stock >= 0)` | Ejemplares disponibles en estantería. |
| **Prestamos** | `RenovacionesCount` | `INT` | `CHECK (<= 1)` | Contador de renovaciones realizadas (máx. 1). |
| **Multas** | `Monto` | `DECIMAL(10,2)` | `CHECK (<= 2000)` | Sanción calculada a $50/día con tope de $2000. |
| **Auditoria** | `Accion` | `NVARCHAR(100)` | `NOT NULL` | Evento auditado (LOGIN, PRESTAMO, DEVOLUCION, etc.). |
