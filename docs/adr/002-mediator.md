# ADR 002 — Mediator para los casos de uso

**Estado:** Aceptado.

## Contexto

Se necesita separar commands y queries de los controladores y aplicar validación y logging de forma transversal.

## Decisión

Utilizar MediatR 12.5.0 (licencia Apache 2.0 en esta versión), con un handler por caso de uso y registro por ensamblado. Los controladores usan `ISender`; Application registra `LoggingBehavior` y `ValidationBehavior`. Los eventos de dominio se despachan mediante notificaciones de MediatR desde la infraestructura. El commit permanece explícito mediante `IUnitOfWork`, sin añadir un TransactionBehavior.

## Alternativas

Invocar servicios o handlers directamente, implementar un mediator propio o utilizar Mediator basado en generación de código.

## Consecuencias

Se reducen las dependencias de los controladores y se reutilizan los behaviors. A cambio, se introduce una dependencia externa y una indirección de ejecución. Para este volumen no se justifica optimizar el coste del despacho sin mediciones. Cualquier actualización de versión requiere revisar compatibilidad y licencia.
