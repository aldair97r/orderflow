# ADR 0002: Outbox e Inbox transaccionales para la mensajería entre módulos

- **Estado:** Aceptado
- **Fecha:** 2026-12-03

## Contexto
Ordering e Inventory se comunican solo por eventos (ADR 0001). Guardar un pedido y publicar
su evento son dos escrituras en sistemas distintos (PostgreSQL y RabbitMQ): si una falla
y la otra no, el sistema queda inconsistente (*dual write*). RabbitMQ entrega
*at-least-once*: un consumidor puede recibir el mismo mensaje más de una vez y fuera de orden.

## Opciones
| Opción | Pros | Contras |
|---|---|---|
| A. Publicar directamente tras `SaveChanges` | Simple | Pierde eventos si el broker falla tras el commit |
| B. Transacción distribuida (2PC) | Atomicidad | RabbitMQ no la soporta; acopla y no escala |
| C. Outbox + Inbox transaccionales | Atomicidad local, reintentos, idempotencia | Latencia de sondeo (~1 s), tablas extra |

## Decisión
Opción C, implementada en `BuildingBlocks.Infrastructure`:
- Un `SaveChangesInterceptor` convierte los eventos de dominio en filas de `outbox_messages`, en la misma transacción.
- `OutboxProcessor` (en el Worker) publica en lotes con `FOR UPDATE SKIP LOCKED`, lo que permite N instancias. El `Id` del outbox es el `MessageId`.
- `IdempotentConsumer` registra `(MessageId, Consumer)` en `inbox_messages` en la misma transacción que los efectos.
- Inventory usa su propio registro de reservas (con *tombstones*) como fuente de verdad ante mensajes desordenados.
- MassTransit 8 (Apache 2.0) se usa solo como transporte. No se usa su outbox porque admite un único *bus outbox* por bus y cada módulo tiene su propio DbContext.

## Consecuencias
- (+) Ningún evento se pierde ni se aplica dos veces.
- (+) La API no depende de RabbitMQ para responder.
- (−) Consistencia eventual: el pedido tarda ~1–2 s en pasar a `Confirmed`. El frontend lo mostrará en tiempo real con SignalR.
- (−) Hay que vigilar los mensajes con `attempts >= 5` y la cola `_error`, y purgar las tablas periódicamente.