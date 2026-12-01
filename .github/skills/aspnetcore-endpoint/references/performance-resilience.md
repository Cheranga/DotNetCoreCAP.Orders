# Performance and Resilience

These techniques are conditional. Do not add caches, retries, queues, or
distributed infrastructure to a simple endpoint without a demonstrated need.

## Efficient Execution

- Bound growing collection reads with contract-defined pagination and stable
  ordering. Apply database projection/filtering before materialization.
- Use asynchronous I/O and propagate cancellation. Do not manufacture async
  wrappers for synchronous in-memory operations.
- Avoid blocking waits and redundant dependency round trips.
- Profile meaningful bottlenecks before optimizing. Do not weaken consistency,
  validation, or access controls to improve a benchmark.
- Streaming requires deliberate cancellation, disposal, buffering, and
  post-response-start failure behavior; do not introduce it solely to avoid
  returning a normal collection.

## Caching

Before adding caching, define freshness, invalidation, scope, key dimensions,
size limits, and behavior during dependency failure.

- Distinguish response caching semantics, server output caching, and application
  data caching. Pick the mechanism matching the requirement.
- Never place private/tenant-specific responses in a shared cache without
  correct authorization/tenant partitioning. Respect HTTP cache directives.
- Account for query parameters, locale, representation, and permission changes
  when defining keys. Do not cache a mutable tracked entity instance.
- Invalidate or version keys on relevant writes. A TTL alone may not satisfy
  correctness requirements.
- Consider stampede control for expensive concurrent misses when justified.
- Do not return stale data as an undisclosed fallback; stale-on-error behavior
  requires an explicit contract.

## Outbound Dependencies

- Use managed `HttpClient` instances through `IHttpClientFactory` or an
  appropriately configured long-lived client. Avoid a new unmanaged client for
  every request.
- Set meaningful dependency timeouts and propagate caller cancellation.
  Distinguish cancellation from dependency timeout when translating outcomes.
- Use supported resilience integration when needed. Bound retries/backoff and
  account for server signals such as `Retry-After`.
- Retry only known transient failures when the operation is safe to repeat.
  Do not blindly retry POSTs, validation failures, or stale concurrency updates.
- Circuit breakers, bulkheads, and request timeouts need explicit requirements
  and meaningful tests, not default decorators around every call.

## Idempotency and Background Work

- HTTP method semantics do not guarantee exactly-once execution. For operations
  where duplicates matter, define the required idempotency behavior.
- If using idempotency keys, define scope, retention, payload mismatch behavior,
  atomic reservation, concurrent submissions, and replay of results.
- Use durable coordination where guarantees must survive restarts or multiple
  instances; an in-memory dictionary is not a distributed guarantee.
- Do not launch unowned fire-and-forget work from a request or retain its scoped
  services. Use a managed worker/queue when background processing is required.
- A 202 response requires honest acceptance/status semantics and an appropriate
  durability decision. Do not imply completion or persistence before it exists.

## Verification

Test applicable page boundaries, cache invalidation/isolation, timeout paths,
safe retry counts, duplicate submissions, and cancellation with controlled
dependencies. Use load tests only where throughput/latency requirements exist;
report the tested workload and thresholds rather than claiming generic speed.
