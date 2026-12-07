# Casos de Uso y Diagramas UML

## Diagrama de Clases (Herencia en Dominio)
```mermaid
classDiagram
    class RecursoBibliografico {
        <<abstract>>
        +int Id
        +string ISBN
        +string Titulo
        +string Autor
        +int Stock
        +ObtenerDetalleEspecifico()* string
    }
    class Libro {
        +string Editorial
        +int NumeroPaginas
    }
    class Revista {
        +int NumeroEdicion
        +string Periodicidad
    }
    class Tesis {
        +string Universidad
        +string GradoAcademico
    }
    RecursoBibliografico <|-- Libro
    RecursoBibliografico <|-- Revista
    RecursoBibliografico <|-- Tesis
```

## Casos de Uso Principales
- **CU-01 Autenticar Usuario:** El usuario ingresa correo y contraseña; el sistema verifica el hash BCrypt y asigna permisos de interfaz según el rol.
- **CU-02 Registrar Préstamo:** El operador ingresa ISBN-13 y carné; el sistema valida multas pendientes, cupo de préstamos y stock antes de confirmar la transacción.
- **CU-03 Procesar Devolución y Multa:** Al devolver un recurso vencido, el sistema genera automáticamente la multa ($50/día, tope $2000) y bloquea futuros préstamos hasta su cancelación.
