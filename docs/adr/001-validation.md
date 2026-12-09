# ADR 001 — Validación por capas

**Estado:** Aceptado.

## Contexto

Las peticiones pueden contener datos inválidos y las reglas de negocio deben cumplirse aunque el agregado se utilice fuera de la API.

## Decisión

Utilizar FluentValidation en Application mediante `ValidationBehavior`, antes de ejecutar el handler. Validar entradas de commands y queries (campos obligatorios, fechas, identificadores y paginación). Los Value Objects y el agregado protegen sus invariantes y transiciones. La comprobación de solapes utiliza una Specification y el agregado recibe el resultado. React Hook Form y Zod anticipan errores de entrada; el servidor sigue siendo la fuente de verdad. La API traduce excepciones a ProblemDetails y el formulario muestra los errores por campo.

## Alternativas

Data Annotations o validaciones manuales en los controladores; centralizar toda la validación en el agregado; representar los errores mediante un tipo Result en lugar de excepciones.

## Consecuencias

Se separan la validación de entrada, las invariantes y la experiencia del usuario. Hay cierta duplicación intencionada de reglas entre capas, que debe mantenerse coherente. Las excepciones con códigos estables simplifican la traducción HTTP, aunque el flujo de error no es explícito en las firmas de los métodos.
