# PORTADA

**UNIVERSIDAD HISPANOAMERICANA**  
**ESCUELA DE INGENIERÍA INFORMÁTICA**  
**CURSO: PROGRAMACIÓN IV**

**PROYECTO PROGRAMADO FINAL:**  
**SISTEMA DE GESTIÓN DE BIBLIOTECA UNIVERSITARIA (SGBU)**

**Docente:**  
Lic. Jonathan Salgado Vega

**Integrantes del Grupo:**  
- Integrante 1 (Arquitectura de Base de Datos y Persistencia ADO.NET)
- Integrante 2 (Capa de Dominio, Catálogo Bibliográfico y Seguridad)
- Integrante 3 (Circulación, Préstamos, Multas y Auditoría)
- Integrante 4 (Interfaz WPF MVVM, Reportería, Respaldos XML y Calidad)

**Fecha de Entrega:**  
Noviembre, 2026

---

# 1. INTRODUCCIÓN Y PROBLEMÁTICA
La gestión bibliotecaria tradicional basada en hojas de cálculo y registros físicos ocasiona pérdida de trazabilidad en los préstamos, desactualización del inventario, omisión en el cobro de sanciones por mora y ausencia de respaldos estructurados. El presente proyecto implementa el Sistema de Gestión de Biblioteca Universitaria (SGBU) sobre .NET 10, WPF con patrón MVVM estricto y acceso a datos nativo mediante ADO.NET y SQL Server 2022.

# 2. CONCLUSIONES
1. **Desacoplamiento mediante Clean Architecture:** La separación en cuatro capas (`Domain`, `Data`, `Services`, `UI`) permitió que los cuatro integrantes desarrollaran en paralelo sin colisiones de código, aislando las reglas de negocio de los detalles de persistencia e interfaz gráfica.
2. **Rendimiento y Control Transaccional con ADO.NET Puro:** El uso directo de `Microsoft.Data.SqlClient`, `SqlDataReader`, `SqlParameter` y `SqlTransaction` eliminó la sobrecarga de mapeadores objeto-relacionales, garantizando integridad ACID en operaciones críticas como préstamos y devoluciones con cálculo automático de multas.
3. **Experiencia de Usuario Moderna en Escritorio:** La implementación del patrón MVVM estricto con `CommunityToolkit.Mvvm` y estilos personalizados tipo Bento/Coral demostró que las aplicaciones WPF pueden ofrecer interfaces responsivas, accesibles (temas claro/oscuro e internacionalización ES/EN) y libres de lógica en el *code-behind*.

# 3. RECOMENDACIONES
1. **Incorporación de Notificaciones Automatizadas:** Integrar un servicio de envío de correos electrónicos (SMTP) para notificar automáticamente a los estudiantes 48 horas antes del vencimiento de sus préstamos.
2. **Lectura de Códigos de Barras / RFID:** Conectar lectores ópticos USB en los puestos de circulación para capturar el ISBN-13 y el carné estudiantil sin digitación manual.
3. **Respaldos en la Nube:** Complementar la exportación local en formato XML con sincronización automatizada hacia almacenamiento en la nube (Azure Blob Storage) para recuperación ante desastres.

# 4. REFERENCIAS BIBLIOGRÁFICAS (FORMATO APA 7.ª EDICIÓN)
- Fowler, M. (2002). *Patterns of enterprise application architecture*. Addison-Wesley Professional.
- Gamma, E., Helm, R., Johnson, R., & Vlissides, J. (1994). *Design patterns: Elements of reusable object-oriented software*. Addison-Wesley.
- Martin, R. C. (2008). *Clean code: A handbook of agile software craftsmanship*. Prentice Hall.
- Martin, R. C. (2017). *Clean architecture: A craftsman's guide to software structure and design*. Prentice Hall.
- Microsoft Corporation. (2025). *ADO.NET overview and Microsoft.Data.SqlClient best practices*. Microsoft Learn. https://learn.microsoft.com/dotnet/framework/data/adonet/
- Microsoft Corporation. (2025). *Model-View-ViewModel (MVVM) pattern in Windows Presentation Foundation*. Microsoft Learn. https://learn.microsoft.com/windows/communitytoolkit/mvvm/
