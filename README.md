# Bookings

[![Continuous Integration](https://github.com/mBarcalaDev/Bookings/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/mBarcalaDev/Bookings/actions/workflows/ci.yml)

Micro-MVP de gestión de reservas de recursos desarrollado como prueba técnica. Permite crear, listar, confirmar y cancelar reservas, evitando solapes entre reservas confirmadas del mismo recurso. Las confirmaciones y cancelaciones generan notificaciones asíncronas simuladas.

## Stack

.NET 8, ASP.NET Core, EF Core 8, PostgreSQL 16, MediatR 12.5, FluentValidation, RabbitMQ y MassTransit 8. Frontend con React, TypeScript (strict), Vite, TanStack Query, React Router, React Hook Form y Zod. Tests con xUnit, Testcontainers, Vitest, Testing Library y Playwright. Integración continua con GitHub Actions.

## Arranque local

Requisitos: SDK .NET 8 (8.0.428 según `global.json`), Docker con Compose, Node.js 24 LTS y npm. PowerShell es necesario únicamente para el script de datos semilla.

```bash
git clone https://github.com/mBarcalaDev/Bookings.git
cd Bookings
docker compose up -d --wait
dotnet tool restore
dotnet restore
dotnet ef database update --project src/Bookings.Infrastructure --startup-project src/Bookings.Api -- --environment Development
```

Docker Compose levanta PostgreSQL y RabbitMQ; la API, el Worker y el frontend se ejecutan localmente. Las migraciones preparan el esquema de reservas y la Outbox. El Worker crea su propio esquema de notificaciones al arrancar.

Abrir tres terminales desde la raíz del repositorio:

**Terminal 1 — API**

```bash
dotnet run --project src/Bookings.Api --launch-profile http
```

**Terminal 2 — Worker**

```bash
dotnet run --project src/Bookings.Notifications.Worker -- --environment Development
```

**Terminal 3 — Frontend**

```bash
cd frontend
npm ci
npm run dev -- --strictPort
```

| Servicio | URL |
| --- | --- |
| Frontend | http://localhost:5173/bookings |
| API | http://localhost:5128/api/bookings |
| Swagger | http://localhost:5128/swagger |
| Health checks | http://localhost:5128/health |
| RabbitMQ Management | http://localhost:15672 |

PostgreSQL escucha en `localhost:5432` y utiliza la base de datos `bookings`. RabbitMQ escucha en `localhost:5672`. El usuario y la contraseña de ambos servicios son `bookings`. Son credenciales exclusivamente locales de desarrollo.

La URL de la API se configura mediante `VITE_API_URL` (por defecto, `http://localhost:5128/api`). Para cambiarla, copiar `frontend/.env.example` a `frontend/.env` y editarlo antes de arrancar Vite. Si se cambia el origen del frontend, ajustar también `Frontend:Origin` en la configuración de la API.

Para detener el sistema, pulsar Ctrl+C en las tres terminales y ejecutar `docker compose down`. Los volúmenes conservan los datos.

## Datos semilla

Con la API y el Worker arrancados, ejecutar desde una cuarta terminal en la raíz:

```powershell
.\scripts\seed.ps1
```

Si la política de ejecución local de Windows bloquea el script:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\seed.ps1
```

El script utiliza la API, no inserciones directas en la base de datos. Genera dos reservas confirmadas adyacentes, una pendiente que se solapa con ambas y otra cancelada de un recurso diferente. Los horarios se calculan para el día siguiente en UTC. Cada ejecución crea cuatro reservas nuevas con recursos diferenciados; no es idempotente.

El script muestra los recursos y los identificadores creados. Se puede filtrar por esos recursos en el frontend. Intentar confirmar la reserva pendiente permite comprobar el error de solape. Se esperan tres notificaciones asíncronas por ejecución (dos confirmaciones y una cancelación).

## Arquitectura

```mermaid
flowchart LR
    Web[React SPA] -. HTTP .-> Api[Bookings.Api]
    Api --> App[Bookings.Application]
    Api --> Infra[Bookings.Infrastructure]
    App --> Domain[Bookings.Domain]
    Infra --> App
    Infra --> Contracts[Bookings.Contracts]
    Infra -. SQL .-> DB[(PostgreSQL)]
    Infra -. Envio .-> Rabbit[RabbitMQ]
    Rabbit -. Consumo .-> Worker[Bookings.Notifications.Worker]
    Worker --> Contracts
    Worker -. SQL .-> DB
```

Las flechas continuas representan referencias entre proyectos; las discontinuas, comunicación en ejecución. Las reservas y las notificaciones comparten una instancia de PostgreSQL, pero tienen esquemas y acceso a datos separados.

| Proyecto | Responsabilidad |
| --- | --- |
| Domain | Agregado Booking, Value Objects, reglas de negocio, Specifications y eventos de dominio. |
| Application | Commands, queries, handlers, puertos y behaviors. |
| Infrastructure | EF Core, repositorios, Unit of Work, Outbox y transporte RabbitMQ. |
| Api | Controladores REST, ProblemDetails, correlación y composition root. |
| Contracts | Contratos versionados de integración, independientes del dominio. |
| Notifications.Worker | Consumo de eventos y registro de notificaciones. |

Domain no referencia otros proyectos. Application solo referencia Domain. Infrastructure implementa los puertos de Application y conoce los contratos de integración. El Worker únicamente comparte Contracts como proyecto de la solución.

### Dominio y casos de uso

`Booking` controla sus cambios de estado mediante `Create`, `Confirm` y `Cancel`, sin setters públicos. Los Value Objects encapsulan identificadores, cliente, correo y rango temporal. `DateTimeOffset` permite recibir fechas con offset y persistirlas en UTC. `TimeProvider` permite controlar el reloj en los tests.

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> Confirmed
    Pending --> Cancelled
    Confirmed --> Cancelled
```

Los commands (`CreateBookingCommand`, `ConfirmBookingCommand`, `CancelBookingCommand`) modifican el agregado y realizan un único commit mediante `IUnitOfWork`. Las queries (`GetBookingsQuery`, `GetBookingByIdQuery`) devuelven DTOs, no entidades de dominio. El repositorio de lectura utiliza `AsNoTracking`, aplica criterios de búsqueda, ordenación y paginación en servidor. No se expone `IQueryable` desde los puertos.

MediatR conecta las peticiones con sus handlers. `LoggingBehavior` registra la ejecución y `ValidationBehavior` valida las peticiones con FluentValidation antes del handler. Las invariantes del dominio se mantienen aunque se invoque el agregado fuera de la API.

### Solapes y concurrencia

Los intervalos son semiabiertos `[Start, End)`. Dos reservas confirmadas del mismo recurso se solapan si `existing.Start < requested.End` y `existing.End > requested.Start`. Los intervalos adyacentes son válidos.

`ConfirmedOverlappingBookingSpec` se traduce a una consulta SQL mediante EF Core. El handler obtiene el resultado y el agregado decide si puede confirmarse. Esta comprobación por sí sola no elimina las condiciones de carrera: PostgreSQL protege el invariante con una restricción de exclusión GiST sobre el recurso y el rango temporal de reservas confirmadas. Además, `xmin` detecta escrituras concurrentes sobre la misma reserva. La infraestructura traduce los conflictos a errores de dominio.

## Eventos y Outbox

```mermaid
sequenceDiagram
    participant C as Cliente HTTP
    participant A as API / MediatR
    participant B as Booking
    participant U as Unit of Work
    participant D as PostgreSQL
    participant P as OutboxPublisher
    participant R as RabbitMQ
    participant W as Notifications.Worker
    C->>A: POST /api/bookings/{id}/confirm
    A->>D: Obtener reserva y comprobar solape
    A->>B: Confirm(hasOverlap, clock)
    B-->>A: Registra BookingConfirmed
    A->>U: SaveChangesAsync
    U->>U: Despachar evento y preparar Outbox
    U->>D: Guardar reserva + Outbox en una transaccion
    D-->>U: Commit
    U-->>A: OK
    A-->>C: 200 OK
    Note over P,W: Procesamiento asincrono independiente de HTTP
    P->>D: Leer pendiente y bloquear fila
    P->>R: Send BookingConfirmedV1
    R-->>P: Confirmacion del envio
    P->>D: Marcar procesado y commit
    R->>W: Entregar mensaje
    W->>D: INSERT notificacion ON CONFLICT DO NOTHING
    W-->>R: ACK tras completar el consumo
```

El agregado registra `BookingCreated`, `BookingConfirmed` y `BookingCancelled`. La Unit of Work despacha los eventos antes de guardar. Los handlers de Application preparan los datos de integración mediante un puerto, y el adaptador de Outbox los convierte en `BookingConfirmedV1` o `BookingCancelledV1`. Crear una reserva no genera un evento de integración. Los eventos de dominio se limpian tras guardar correctamente.

El cambio de estado y el mensaje de `outbox_messages` se persisten en la misma transacción de EF Core. La petición HTTP no depende del envío al broker. Un `BackgroundService` del proceso API recoge mensajes pendientes mediante `FOR UPDATE SKIP LOCKED`, limitando el envío a 10 segundos. Si no puede enviarlos, incrementa los intentos y programa un reintento con espera exponencial hasta un máximo de 300 segundos entre intentos.

La entrega es **al menos una vez**, no exactamente una vez. Si el mensaje llega al broker pero falla el marcado de la Outbox, puede reenviarse. El Worker deduplica por `EventId` usando la clave primaria de `notifications.records` y `INSERT ... ON CONFLICT DO NOTHING`. El log de notificación se genera cuando se inserta un registro nuevo. No se garantiza orden global de entrega ni se envían correos reales.

### Topología RabbitMQ

Se utiliza MassTransit con envío directo a `queue:booking-notifications`, no publicación por tipo con `Publish<T>`. Para este MVP existe un único consumidor lógico de notificaciones.

```mermaid
flowchart LR
    P[OutboxPublisher] --> E["Exchange: booking-notifications"]
    E -->|Binding| Q["Cola durable: booking-notifications"]
    Q --> W[BookingNotificationConsumer]
    W -->|Fallo tras reintentos| X["Exchange: booking-notifications_error"]
    X -->|Binding| EQ["Cola: booking-notifications_error"]
```

MassTransit configura los exchanges y bindings del endpoint; se desactiva `ConfigureConsumeTopology` porque no necesitamos suscripciones por tipo de evento. La cola principal es durable y no se elimina automáticamente. Los dos tipos de mensaje llegan al mismo endpoint. El Worker realiza tres reintentos (1, 3 y 5 segundos) ante un fallo de consumo; si persiste, MassTransit mueve el mensaje a la cola de error (`booking-notifications_error`, DLQ del consumidor). Los reintentos del publicador se gestionan por separado en la Outbox.

Los contratos incluyen `EventId`, `OccurredAtUtc`, `CorrelationId`, `BookingId`, `ResourceId`, `Start`, `End`, `CustomerEmail` y, para cancelaciones, `Reason`. El identificador de correlación se recibe o genera en la API, se propaga al mensaje y se registra en los logs y en la tabla de notificaciones. El `MessageId` de MassTransit coincide con `EventId`.

## API REST

| Método y ruta | Respuesta esperada |
| --- | --- |
| POST `/api/bookings` | 201 + Location e id; 400 si los datos son inválidos. |
| GET `/api/bookings` | 200 con items, page, pageSize y totalCount; 400 por filtros inválidos. |
| GET `/api/bookings/{id}` | 200 o 404. |
| POST `/api/bookings/{id}/confirm` | 200, 404, 409 por conflicto o 422 por transición inválida. |
| POST `/api/bookings/{id}/cancel` | 200, 404, 409 por concurrencia o 422 por transición inválida. |

Filtros del listado: `resourceId`, `from`, `to`, `page`, `pageSize` (1–100) y `sort` (`StartAscending`, `StartDescending`, `CreatedAtAscending`, `CreatedAtDescending`). El rango busca intersecciones, no únicamente reservas contenidas por completo en él.

Los errores se traducen a ProblemDetails con `code`, `correlationId` y, en validación, `errors` por campo. Ejemplos: `booking.overlap` (409), `booking.invalid_transition` (422), `booking.concurrent_update` (409). La API dispone de Swagger en Development, CORS para el frontend y `/health` para PostgreSQL y RabbitMQ (503 si alguna comprobación falla).

## Frontend

Se ha elegido React porque el alcance de tres pantallas encaja con una SPA pequeña, con componentes reutilizables y TypeScript. TanStack Query gestiona el estado remoto sin añadir una librería de estado global; React Hook Form y Zod gestionan los formularios y las validaciones de cliente. Los estilos son CSS nativo, sin framework visual.

```text
frontend/src/
  api/          Cliente HTTP, ApiError y endpoints tipados
  components/   GenericTable<T>, estados y errores
  hooks/        Consultas, mutaciones e invalidacion de cache
  pages/        Listado, creacion y detalle
  types/        Contratos TypeScript
  utils/        Conversion y formato de fechas
  test/         Configuracion de testing
```

Rutas: `/bookings`, `/bookings/new` y `/bookings/:id`. Los filtros del listado se almacenan en la URL y se conservan al navegar al detalle y volver mediante el enlace de retorno. Las páginas consumen hooks, no llaman a `fetch` directamente. `GenericTable<T>` recibe columnas tipadas y una función de renderizado por columna, sin depender de reservas; admite clic y Enter. La carga, el estado vacío del listado y los errores se muestran explícitamente. Las fechas se visualizan en hora local y se envían en UTC. Tras una mutación se invalida la caché correspondiente.

## Tests y comprobaciones

Con Docker Desktop (o el motor Docker equivalente) arrancado, desde la raíz:

```bash
dotnet test Bookings.sln
```

Los tests de integración utilizan Testcontainers con instancias independientes de PostgreSQL y RabbitMQ; no necesitan los servicios del Compose local. Cubren persistencia, concurrencia, Outbox, deduplicación y confirmación HTTP con WebApplicationFactory y recepción del evento de integración.

Los tests de dominio cubren Value Objects, reglas de fechas, solapes y transiciones. Los de Application cubren handlers y validación. En el frontend se prueban cabeceras, filas, estado vacío y selección de la tabla mediante clic y Enter:

```bash
cd frontend
npm ci
npm run build
npm run lint
npm test
```

### Comprobación manual de la mensajería

Con el sistema arrancado, utilizar las reservas del script o crear otras desde el frontend. Confirmar una reserva válida, intentar confirmar otra solapada y comprobar que el segundo intento no genera una notificación. Confirmar una adyacente debe funcionar.

Para comprobar la recuperación del broker, ejecutar `docker compose stop rabbitmq`, confirmar una reserva pendiente sin solape y comprobar que la API responde 200. Después ejecutar `docker compose start rabbitmq`. La Outbox debe terminar enviando el evento y el Worker registrándolo. Durante la caída, `/health` puede devolver 503 sin impedir esa confirmación.

Consultas de diagnóstico (base de datos `bookings`):

```sql
SELECT id, type, attempts, last_error, processed_at_utc
FROM outbox_messages
ORDER BY occurred_at_utc DESC;

SELECT event_type, booking_id, correlation_id, received_at_utc, reason
FROM notifications.records
ORDER BY received_at_utc DESC;
```

## Integración continua

El workflow `.github/workflows/ci.yml` ejecuta tres jobs independientes en Linux ante pushes a `main` y `feature/**` y pull requests a `main`:

- **Backend:** restauración, compilación en Release y tests con xUnit y Testcontainers.
- **Frontend:** instalación con `npm ci`, lint, tests con Vitest y compilación de producción.
- **E2E:** Playwright con Chromium contra la aplicación real, PostgreSQL, RabbitMQ y el Worker de notificaciones.

El test E2E comprueba la creación, confirmación y cancelación de reservas, el rechazo de solapes (HTTP 409 y código `booking.overlap`), la aceptación de reservas adyacentes y la confirmación de una reserva previamente bloqueada tras cancelar la que provocaba el conflicto.

En CI, se prepara una base de datos limpia y se mantienen la API y el Worker activos hasta verificar en PostgreSQL las cuatro notificaciones esperadas: tres confirmaciones y una cancelación. Así, el publicador de la Outbox puede completar su trabajo incluso después de finalizar Playwright.

Los resultados de los tests del backend, la compilación del frontend, el informe de Playwright y los logs de API y Worker se conservan como artefactos durante siete días.

### Ejecutar Playwright en local

Con Docker arrancado y sin otros procesos ocupando los puertos del proyecto, ejecutar desde la raíz:

```bash
docker compose up -d --wait
dotnet tool restore
dotnet ef database update --project src/Bookings.Infrastructure --startup-project src/Bookings.Api -- --environment Development
```

Arrancar el Worker en una terminal:

```bash
dotnet run --project src/Bookings.Notifications.Worker -- --environment Development
```

En otra terminal, desde la raíz:

```bash
cd frontend
npm ci
npx playwright install chromium
npm run test:e2e
```

En Linux, si faltan las dependencias del navegador, utilizar `npx playwright install --with-deps chromium`.

Playwright arranca automáticamente la API y el frontend si no están disponibles. El test crea un recurso único en cada ejecución y utiliza fechas futuras. La comprobación de las cuatro notificaciones en base de datos es un paso adicional del pipeline de CI; no forma parte del test de navegador ejecutado en local.

Para ver la ejecución en el navegador o consultar el informe:

```bash
npm run test:e2e -- --headed
npx playwright show-report
```

Al terminar, detener el Worker con Ctrl+C y ejecutar `docker compose down` desde la raíz para detener la infraestructura sin eliminar sus volúmenes.

## Decisiones de arquitectura (ADRs)

- [001 — Validación](docs/adr/001-validation.md)
- [002 — Mediator](docs/adr/002-mediator.md)
- [003 — Solapes y concurrencia](docs/adr/003-overlap-concurrency.md)
- [004 — Outbox, broker e idempotencia](docs/adr/004-outbox-messaging.md)
- [005 — Tabla genérica](docs/adr/005-generic-table.md)

## Qué haría con más tiempo

- Contenerizar también la API, el Worker y el frontend para simplificar el arranque.
- Añadir tests de arquitectura y ampliar la cobertura E2E con más escenarios funcionales.
- Incorporar métricas y alertas sobre la Outbox, trazas OpenTelemetry y un procedimiento de recuperación de la DLQ.
- Separar físicamente la persistencia del Worker y gestionar su esquema mediante migraciones. Definir políticas de retención de mensajes y notificaciones.
- Incorporar suscripciones por tipo de evento si aparecen nuevos consumidores y actualizaciones en tiempo real con SignalR si el producto lo necesita.

Autenticación, autorización, envío real de emails, i18n y despliegue cloud quedan fuera del alcance de la prueba.

## Uso de IA

Durante el desarrollo he utilizado ChatGPT como apoyo para analizar el enunciado, plantear la arquitectura, generar y revisar código y tests, resolver errores de compilación y ejecución y preparar esta documentación. He ido integrando los cambios por bloques y realizando comprobaciones locales de los casos de uso, la mensajería y el frontend. Las propuestas generadas se han adaptado al proyecto y su comportamiento debe poder verificarse mediante el código, los tests y los pasos de ejecución descritos.
