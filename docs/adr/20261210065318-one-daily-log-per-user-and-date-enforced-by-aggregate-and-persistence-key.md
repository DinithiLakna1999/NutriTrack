# One DailyLog per user and date, enforced by the aggregate and by the persistence key

## Status
Accepted

## Context
Daily totals are per user per calendar day. The domain has no view across instances and no I/O,
so it cannot know whether another `DailyLog` for the same (user, date) exists. Persistence is out
of scope for Story 60, but the rule must still be stated so the PostgreSQL and Cosmos stores
implement it.

## Decision
`DailyLog.Create(userId, date)` requires both values (`DAILYLOG_IDENTITY_REQUIRED`), and
`AddEntry` validates before mutating, rejecting another user (`DAILYLOG_USER_MISMATCH`), another
date (`DAILYLOG_DATE_MISMATCH`) and a repeated `MealEntryId` (`DAILYLOG_DUPLICATE_ENTRY`).
Uniqueness across instances is left to persistence: a unique key on `(user_id, log_date)` in
PostgreSQL, and partition key `/userId` with a date-derived document id in Cosmos DB.

## Consequences
- A single instance can never hold another user's or day's entries, and a rejected add is a no-op.
- The domain alone does not stop two logs for the same day; until a store exists nothing enforces
  it. The store stories must add the key; this ADR and `docs/domain-model.md` are the reminder.
- `Entries` is a cached `ReadOnlyCollection`, so reading it does not allocate.

## Alternatives
- A domain service or repository check for existing logs: rejected, it needs I/O in the domain
  and is racy without a database constraint anyway.
