# HTTP Contracts and Compatibility

## Define the Contract First

Specify method, route, binding sources, input shape, output shape, access,
status codes, content types, headers, and applicable limits before coding.
Resolve consequential ambiguity rather than inventing business behavior.

- GET reads must not mutate business state. POST normally creates a resource or
  initiates an operation. PUT replaces the defined editable representation;
  PATCH applies explicitly defined partial-update semantics.
- Decide whether PUT can create an absent resource. Do not infer upsert.
- PATCH must distinguish omitted values from explicit null where relevant;
  an ordinary nullable request record does not automatically provide that.
- DELETE may return 204 on success. Specify behavior for repeated deletion;
  idempotency does not require identical response status on every call.
- Use meaningful resource routes and constraints. Route constraints select
  routes, not validation error responses; an invalid constrained identifier may
  yield 404 before the handler executes.
- Endpoint names must be unique within the application's endpoint naming scope.

## Binding and DTOs

- Explicitly define route, query, body, form, header, and service binding when
  inference is ambiguous. Do not rely on GET request bodies.
- Request contracts must allow only intended client inputs; keep server-managed
  ownership and audit fields out. Concurrency preconditions may be inputs without
  becoming editable entity fields. Map deliberately rather than binding entities.
- Separate request/response contracts from handlers. Prefer immutable records.
  Prefer `Request` / `Response` names; use `Dto` for other transport projections
  when it clarifies purpose.
- Do not expose persistence navigation graphs or internal domain state.
  Use simple projection/mapping; a mapping framework is not required.
- Define nullability, omission/default behavior, enum representation, dates,
  time zones, and identifier formats intentionally.
- Handle serialization settings consistently with actual runtime configuration,
  not assumptions about a library's defaults.
- Bound collection inputs and uploads where relevant. Ask for business limits
  when they are unspecified; do not choose arbitrary caps.

## Results and Status Codes

Prefer `TypedResults` and `Results<T1, T2, ...>` for known handler outcomes.

| Status | Typical use |
|---|---|
| 200 | Successful operation returning a representation |
| 201 | Resource creation, with `Location` identifying the created resource |
| 202 | Accepted work with explicit processing/status semantics, not completed work |
| 204 | Successful operation with no response body |
| 400 | Binding or request-validation failure |
| 401 / 403 | Authentication challenge / insufficient permission |
| 404 | Missing resource or intentional existence concealment |
| 409 | Business/state conflict |
| 412 | Failed HTTP precondition such as an `If-Match` mismatch |
| 415 | Unsupported request media type |
| 429 | Rate limit exceeded |

- Use named-route creation links where practical, or a route-aware alternative.
  Verify `Location` under route prefixes/path bases; do not assume root hosting.
- Choose one concurrency contract deliberately; do not interchange 409 and 412
  without defining whether the client uses HTTP preconditions.
- Return ProblemDetails for application-controlled API errors and field-error
  problems for validation. Account for framework responses too; see
  [errors and observability](errors-observability.md).
- Do not invent an envelope for every successful response or expose exceptions
  as return contracts.

## Collections and Compatibility

- Define pagination, filtering, allowed sort fields, deterministic ordering,
  and maximum page size when collection size can grow.
- Choose offset or cursor pagination based on required navigation and
  consistency. Cursor formats and tie-breaking must be stable.
- Specify empty-list behavior and pagination response shape. Do not manufacture
  counts if they are expensive and not required.
- Versioning is conditional on compatibility needs, not mandatory infrastructure.
  Ask before introducing a versioning strategy/package.
- During refactoring preserve routes, endpoint names used by clients/link
  generation, schemas, field errors, statuses, headers, and normalization order.
- Preserve intentional security behavior too. A requested contract change needs
  coordinated tests, OpenAPI, and documentation updates.
