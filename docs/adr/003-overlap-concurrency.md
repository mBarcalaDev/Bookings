# ADR 003 — Solapes y control de concurrencia

**Estado:** Aceptado.

## Contexto

Dos confirmaciones simultáneas pueden superar una comprobación previa de solapes y producir reservas incompatibles si no existe protección en persistencia.

## Decisión

Modelar intervalos semiabiertos `[Start, End)` y utilizar `ConfirmedOverlappingBookingSpec` para comprobar en PostgreSQL el mismo recurso, estado Confirmed, intersección temporal y exclusión del identificador actual. Añadir una restricción de exclusión GiST (`btree_gist`, rango `tstzrange` con límites `[)`) para impedir solapes confirmados incluso bajo concurrencia. Usar `xmin` para detectar modificaciones simultáneas sobre la misma reserva. La Unit of Work traduce las excepciones de exclusión y concurrencia a códigos de dominio.

## Alternativas

Comprobación en aplicación sin protección adicional; bloqueos por recurso; aislamiento serializable con política de reintentos; solo concurrencia optimista por fila.

## Consecuencias

La base de datos garantiza el invariante entre distintas filas y permite la adyacencia. `xmin` protege cambios sobre una misma fila, pero por sí solo no resolvería dos confirmaciones de reservas diferentes. La restricción introduce dependencia de PostgreSQL y coste de mantenimiento del índice. Los conflictos se devuelven al cliente para que pueda actualizar y reintentar.
