# ADR 005 — Tabla genérica en React

**Estado:** Aceptado.

## Contexto

El listado debe ser reutilizable, accesible mediante teclado y estar desacoplado de los datos y las reglas del dominio de reservas.

## Decisión

Implementar `GenericTable<T>` con `rows`, `columns`, `getRowKey`, `onRowClick` opcional y `emptyMessage`. Cada `TableColumn<T>` define una cabecera y una función `render` que permite acceder a propiedades anidadas y utilizar componentes de presentación. La tabla usa HTML semántico y las filas activables reciben foco y responden a Enter. El listado decide los datos, los filtros y la navegación; los estados de carga y error se gestionan en la página. Los tests utilizan un tipo de cliente para demostrar que no depende de Booking.

## Alternativas

Tabla específica de reservas; función de renderizado de la fila completa; librería de tablas con estado interno, ordenación y paginación.

## Consecuencias

Se obtiene un componente pequeño y tipado sin introducir dependencias adicionales. La definición de columnas facilita reutilizarlo para distintos DTOs. La página conserva el control sobre la ordenación y paginación en servidor. Funcionalidades avanzadas como selección múltiple, virtualización o una cuadrícula con navegación compleja requerirían ampliar el diseño.
