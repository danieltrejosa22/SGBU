# Documentación de Procedimientos Almacenados

1. **`sp_ObtenerCatalogoPaginado`**: Implementa paginación *server-side* utilizando `OFFSET @Offset ROWS FETCH NEXT @TamanoPagina ROWS ONLY` y devuelve el total de coincidencias mediante un parámetro `OUTPUT` (`@TotalRegistros`).
2. **`sp_RegistrarPrestamo`**: Valida atómicamente: existencia del usuario, ausencia de multas pendientes (`THROW 50002`), cumplimiento del límite de préstamos por rol (`THROW 50003`) y disponibilidad de stock (`THROW 50005`). Descuenta stock y crea el préstamo.
3. **`sp_RegistrarDevolucion`**: Calcula los días de retraso (`DATEDIFF`), aplica la tarifa configurada ($50/día hasta un máximo de $2000), inserta la multa pendiente si corresponde, marca el préstamo como `Devuelto` e incrementa el stock del recurso.
