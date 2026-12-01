# Persistence and Concurrency

## Technology and Lifetimes

- Use the selected persistence technology; this reference does not mandate EF
  Core or a repository layer. Ask before choosing a database/provider.
- For EF Core, use a scoped `DbContext` or an appropriately owned context from a
  factory. Do not inject a scoped context into a singleton.
- `DbContext` is not thread-safe. Do not run parallel operations on one context
  or share it across requests.
- Propagate cancellation into queries, saves, and other cancellable I/O.
- Do not use `Task.Run`, `.Result`, or `.Wait()` to wrap ordinary database calls.

## Queries

- Project only required response fields in the database query where possible.
  Use no-tracking queries for reads that do not need tracked entities.
- Apply tenant/ownership filters before materialization. Check update/delete
  predicates too; refer to [security](security.md).
- Apply filters, deterministic ordering, and pagination before materializing
  collections. Avoid unbounded loads and N+1 query loops.
- Avoid unnecessary existence/count queries when the same operation can return
  the required result. Do not remove checks that enforce actual semantics.
- Parameterize raw commands and allowlist dynamic identifiers.
- Keep `IQueryable` and persistence entities inside the application boundary;
  do not let response serialization trigger lazy loading.
- Assess indexes and query plans for meaningful bottlenecks, not speculative
  micro-optimizations.

## Writes and Invariants

- Map only allowed editable fields; preserve server-owned identifiers, ownership,
  timestamps, and concurrency values.
- Enforce uniqueness, relationships, and required invariants at the persistence
  boundary. Validation prechecks do not eliminate races.
- Handle expected provider failures specifically and translate only known
  conditions into safe API conflicts. Do not treat all database exceptions as
  "not found" or "duplicate."
- Use tracking when it simplifies updates. For bulk/direct updates, account for
  bypassed tracking, domain logic, and concurrency handling.
- Check affected-row results where they determine absence, permission, or conflict;
  do not report success when nothing matching the required predicate changed.

## Transactions and Concurrency

- Define atomicity for operations with multiple writes. Use explicit transactions
  only when required; understand the provider's existing save behavior.
- Choose a deliberate optimistic concurrency contract for competing updates.
  Handle tokens/versions and conflict responses; do not silently overwrite
  or retry stale user edits.
- If using `ETag` / `If-Match`, coordinate token representation and 412 handling
  with [HTTP contracts](http-contracts.md).
- Coordinate execution strategies/retries with transactions according to the
  provider. Retrying a multi-step write must not duplicate effects.
- A database transaction does not atomically include an unrelated broker/API.
  When reliable publication is required, discuss an outbox or other supported
  design rather than promising exactly-once behavior.

## Schema and Verification

- Update migrations/schema only when the change needs it. Do not silently apply
  destructive migrations to shared or production data.
- Test provider-specific behavior against an isolated matching provider;
  in-memory doubles do not prove constraints or concurrency.
- Cover relevant query boundaries, uniqueness, rollback, concurrent edits, and
  cross-tenant predicates using [persistence tests](testing.md).
