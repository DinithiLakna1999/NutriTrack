# Persistence abstraction and string entity identities

- Status: Accepted
- Date: 2026-11-04

## Context

Version 1 uses LiteDB as a zero-cost database and needs a persistence boundary that can later be replaced by EF Core and PostgreSQL. Story 10 will add persistence tests, and those tests are expected to use per-test LiteDB in-memory databases created with `new LiteDatabase(new MemoryStream())`.

## Decision

`NutriTrack.Domain.Common.IEntity` exposes a mutable `string Id`. Feature entities are expected by convention to store GUID values in that string identity; this scaffold does not enforce that convention. Domain and Api expose no LiteDB or BSON types. The generic `IRepository<TEntity>` port is asynchronous and constrained to `class, IEntity`. `LiteDbRepository<TEntity>` uses the entity type name as the collection name, maps `IEntity.Id` to LiteDB's `_id` through `BsonMapper`, uses `new BsonValue(id)` for string identifiers, and wraps synchronous LiteDB operations in `Task.Run` with cancellation tokens. `AddPersistence` binds and validates `LiteDb:FileName`, sets `BsonMapper.Global.EmptyStringToNull` to `false`, registers `ILiteDatabase` as a singleton, and registers the open generic repository as scoped. The generic repository is transitional; downstream features should add aggregate-specific interfaces.

## Consequences

- Persistence can move to EF Core/PostgreSQL behind the port without changing callers.
- LiteDB remains a single-process V1 choice, not a multi-process deployment target.
- The Story 10 in-memory persistence test strategy is planned but is not implemented in this story; there is no test project yet.
- Cancellation is observed when scheduling the `Task.Run` work, but a LiteDB call that has already started is synchronous and cannot be interrupted mid-operation.
