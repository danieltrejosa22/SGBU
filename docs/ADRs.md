# Architecture Decision Records (ADRs)

## ADR-001: Uso de ADO.NET Puro en lugar de Entity Framework
- **Estado:** Aceptado.
- **Contexto:** El proyecto exige control granular sobre transacciones, procedimientos almacenados y lectura rápida sin ORM.
- **Decisión:** Implementar `Microsoft.Data.SqlClient` encapsulado en un patrón `UnitOfWork` con `SqlTransaction` y mapeo manual vía `SqlDataReader`.

## ADR-002: Estrategia Table-Per-Hierarchy (TPH) para Catálogo
- **Estado:** Aceptado.
- **Contexto:** Se requiere manejar `Libro`, `Revista` y `Tesis` mediante herencia en C# y consultas paginadas rápidas en SQL Server.
- **Decisión:** Consolidar los atributos comunes y específicos en `RecursosBibliograficos` discriminados por `TipoRecurso`, evitando `JOIN` costosos en búsquedas paginadas.
