# ADR 004 — Outbox, broker e idempotencia

**Estado:** Aceptado.

## Contexto

Persistir una reserva y enviar un evento al broker son operaciones independientes. Si una falla, una doble escritura directa puede perder eventos o dejar datos inconsistentes.

## Decisión

Guardar el cambio del agregado y los eventos de integración en una Outbox propia mediante un único `SaveChangesAsync`. Un proceso en segundo plano envía los pendientes a RabbitMQ con MassTransit, usando bloqueo `FOR UPDATE SKIP LOCKED`, timeout y reintentos exponenciales. Se utiliza `Send` a una cola durable compartida por los dos tipos de evento porque solo existe un consumidor lógico. El Worker registra notificaciones con clave primaria `EventId` y `ON CONFLICT DO NOTHING`; configura tres reintentos y cola de error.

## Alternativas

Envío síncrono desde el handler; Outbox de EF Core de MassTransit; RabbitMQ.Client directamente; publicación por tipo con suscripciones independientes.

## Consecuencias

La API puede completar el cambio aunque el broker esté caído. La entrega es al menos una vez, con deduplicación de la persistencia del consumidor, no exactamente una vez. La Outbox propia permite controlar el funcionamiento a cambio de mantener el publicador, sus bloqueos y reintentos. Para varios consumidores independientes convendría evolucionar a publicación por tipo. No se garantiza orden global; se necesitan políticas operativas de retención y recuperación de mensajes fallidos.
