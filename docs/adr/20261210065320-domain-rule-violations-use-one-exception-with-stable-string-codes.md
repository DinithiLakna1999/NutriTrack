# Domain rule violations use one exception with stable string codes

## Status
Accepted

## Context
Tests and the future API (RFC 7807 problem details) need a machine-readable reason for every
rejection. The gold-standard corpus pattern (`principles/typed-errors.md`;
`vertical-slices/azure/src/WidgetOrders.Slice.Api/Errors/DomainException.cs`) is an abstract
`DomainException` carrying a stable `ErrorCode`, with one subclass per kind (validation 400,
insufficient credits 402, not found 404, conflict 409) so the HTTP edge maps exception type to
status. Story 60 instead mandates a single `DomainRuleViolationException`
carrying a stable `Code`. Primitive value types are structs, so `default` values cannot be
prevented, and Task 64 requires `UserId` to reject empty values and `LogDate` to be non-default.

## Decision
This keeps the corpus's stable code but deliberately departs from its subclass-per-kind half,
because the story requires a single type: every rule throws `DomainRuleViolationException` with a code from `DomainErrorCodes`, whose
values equal their names (UPPER_SNAKE). Value types have validating `From` factories
(`USER_ID_REQUIRED`, `ENTITY_ID_REQUIRED`, `LOG_DATE_REQUIRED`; `ServingUnit` reuses
`FOOD_SERVING_UNIT_REQUIRED`) and an `IsEmpty` flag for `default`, which aggregates check with
their own identity codes. `UserId` is string-backed (an opaque token subject), compared ordinally.

## Consequences
- Callers catch one type and switch on `Code`; tests assert codes, never messages.
- Codes are a contract: renaming one is a breaking change. Tests check every code is unique,
  documented in `docs/domain-model.md`, and thrown by at least one rule.
- Null arguments remain `ArgumentNullException` (programming errors, not domain rules).
- Mapping codes to HTTP status will need a table in the API layer instead of per-type handlers.

## Alternatives
- Exception subclass per rule or kind (corpus pattern): declined, the story mandates one type.
- Guid-backed `UserId`: declined, it assumes the token subject is a Guid.
