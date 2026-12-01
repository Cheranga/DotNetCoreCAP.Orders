# Unit and Integration Testing

## Choose the Layer by the Behavior

Testing is part of delivering an endpoint. Use suitable coverage, not every
layer for every operation.

| Layer | Verify |
|---|---|
| Unit | Isolated validation, calculations, state transitions, and complex operation logic |
| HTTP integration | Routing, binding, DI, middleware, authorization, serialization, status codes, headers, and errors |
| Persistence integration | Provider-specific queries, constraints, transactions, and concurrency |

- A simple endpoint may primarily need HTTP integration tests. Complex business
  rules usually warrant focused unit tests too.
- Direct handler invocation does not prove HTTP pipeline behavior.
- Test outcomes, not private methods, folder names, or implementation structure.
- Avoid repeating the entire matrix at every layer. Unit tests can exhaust rule
  boundaries while HTTP tests verify representative cases and integration.

## Framework and Organization

- Prefer xUnit for new test projects. An available runner/framework is a technical
  compatibility constraint, not a reason to copy poor test design or migrate an
  unrelated test suite.
- Use descriptive names, one behavior per test, and parameterized tests for
  related cases. In xUnit, use `[Fact]` and `[Theory]`.
- Organize tests by endpoint use case. Prefer partial classes split by scenario
  category when coverage warrants it; do not split a few small tests into many
  files unnecessarily.
- Example: `CreateTodoTests.cs` for shared setup, with
  `CreateTodoTests.Success.cs`, `.Validation.cs`, and `.Failure.cs` as needed.
  Partial declarations must use the same namespace, name, and modifiers.
- Keep helpers small and setup explicit. Share immutable or expensive resources,
  not mutable business state.
- Use the available assertion library; framework assertions are sufficient for
  new tests unless an additional library provides a concrete benefit.

## Unit Tests

- Use real domain objects and validators for isolated rules.
- Cover absent/null/empty values, exact limits and just-outside limits, relevant
  cross-field combinations, and normalization order.
- Invoke asynchronous validators asynchronously. Verify cancellation
  propagation where it is a meaningful requirement.
- Replace collaborators at external boundaries. Prefer simple deterministic
  fakes; use NSubstitute when a mocking library is justified and available or
  needed. Do not mock EF Core query providers to prove database behavior.
- Use explicit deterministic data by default. Use Bogus only when varied data
  materially helps; keep seeds/reproduction information stable.
- Control time with `TimeProvider` when time affects behavior. Avoid sleeps and
  fragile assertions against random identifiers or the current clock.

## HTTP Integration Tests

- Use `WebApplicationFactory<Program>` with `HttpClient` for an in-process host.
  Expose the entry point to tests appropriately, for example through a partial
  `Program` class. Add `Microsoft.AspNetCore.Mvc.Testing` compatible with the
  target framework when needed.
- Configure environments and dependencies through the test host. Replace
  dependencies before host construction, and ensure replacements do not leave
  competing registrations or incompatible lifetimes.
- Ensure mutable stores/databases are isolated per test or reset safely.
  A fresh client from a shared factory does not imply a fresh singleton store.
- Dispose owned clients, factories, responses, and external resources. Keep
  fixture ownership clear; do not dispose resources owned by another fixture.
- Disable automatic redirects when verifying 401/403 or redirect behavior.
  Distinguish authentication challenges from successful HTML login responses.
- Use a controlled test authentication scheme when testing authorization.
  Exercise actual policies with relevant claims rather than disabling them.
- Never use production credentials, databases, or services in routine tests.

### Applicable HTTP Scenario Matrix

- Success: status, complete response shape, content type, and relevant headers;
  creation `Location` must identify a retrievable resource.
- Validation: status, problem content type, expected field keys/messages, and
  absence of unintended side effects.
- Binding: malformed JSON, missing bodies, omitted required values, invalid
  route/query values, and unsupported media types as applicable.
- Missing resource: documented outcome and no information leakage.
- Access: anonymous, authenticated-but-forbidden, authorized, wrong owner, and
  wrong tenant where relevant.
- State: update semantics, immutable fields, concurrency conflicts, duplicate
  submissions, and transactional failure paths where implemented.
- Collections: empty results, deterministic ordering, boundaries, pagination,
  and filters without cross-test assumptions.
- Errors: unexpected dependency failure yields a safe response, not leaked
  exception details or success-shaped fallback data.
- OpenAPI: generate and inspect the actual document, including security and
  error metadata. See [OpenAPI checks](openapi.md).

Do not demand scenarios an endpoint cannot produce. Avoid asserting incidental
JSON property order, framework-generated trace IDs, or unspecified list order.

## Persistence Integration Tests

- Use an isolated instance of the production database engine/provider when
  testing provider-specific semantics; containers are an option, not a mandate.
- SQLite or in-memory doubles can support limited tests but do not prove another
  provider's translation, collation, constraints, transactions, or concurrency.
- Apply the relevant schema/migrations. Use isolated databases, schemas, or
  safely managed fixtures so parallel tests cannot interfere.
- Test uniqueness/concurrency and rollback outcomes where required. Concurrent
  operations need separate scopes/contexts.
- Name and separate tests needing external infrastructure, and report missing
  prerequisites rather than treating skipped integration coverage as verified.

## Execution and Maintenance

- Run the smallest relevant test selection, escalating when failures or shared
  infrastructure changes warrant broader coverage.
- Run `dotnet build` for compilation-affecting changes and appropriate
  `dotnet test` commands for changed behavior. Use the actual project/solution
  paths and runner options supported by the project.
- Verify the configured publish mode when trimming/AOT or deployment changes are
  in scope; a normal test host does not prove publish compatibility.
- Investigate failures; do not weaken assertions to make refactoring pass.
- Use available coverage tooling when useful to identify gaps. Do not invent a
  coverage target or add tooling solely to obtain a percentage.
- Report commands, outcomes, missing infrastructure, and remaining gaps. Only
  claim tests passed when their execution and results were verified.
