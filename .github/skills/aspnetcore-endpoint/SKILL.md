---
name: aspnetcore-endpoint
description: >
  Create, update, and refactor modern ASP.NET Core Minimal APIs end to end.
  Covers endpoint architecture, HTTP contracts, FluentValidation,
  authorization, persistence, ProblemDetails, optional OpenAPI documentation,
  and unit and integration tests. Use for endpoint implementation and related
  API infrastructure.
---

# ASP.NET Core Minimal API Development

## Objective and Precedence

Deliver maintainable, secure, and verified Minimal API endpoints. Follow the
project's established architecture and conventions. Use this skill's defaults
when the project has no established approach for the requested work.

- Explicit task requirements and established project conventions take
  precedence over this skill's design defaults.
- **Must / do not** and unqualified directives state requirements.
  **Prefer / default** state the normal choice. **When / if** introduce
  applicability conditions, not work to add automatically.
- Inspect the application to discover its architecture, conventions,
  contracts, dependencies, hosting, persistence, and technical constraints.
- Use supported APIs for the target .NET version and installed packages. Do not
  silently upgrade frameworks or change compiler, nullable, or warning settings.
- When packages are needed, select maintained stable releases compatible with
  the target framework; avoid known vulnerabilities and preview packages unless
  explicitly required. Do not hard-code today's package versions into this skill.
- Apply this guidance to new endpoints and the requested refactoring scope.
  Preserve existing public contracts and behavior during refactoring unless
  changes are explicitly authorized. Do not migrate unrelated endpoints.
- If an explicit requirement conflicts with an established project convention
  or a technical constraint, explain the conflict and ask for a decision.

## Workflow

1. Establish the use case, target framework, integration points, and requested
   scope. Identify contracts that must remain compatible.
2. Define the method, route, binding sources, request/response shapes, success
   and failure outcomes, access policy, and relevant limits.
3. Read the core references below, plus the conditional references needed for
   this work. Do this before choosing the implementation.
4. Implement the endpoint using the established project architecture, or
   vertical slices when no architecture is established, with applicable
   validation, authorization, persistence, and error handling.
5. When API documentation is in scope or already configured, add accurate
   metadata using the project's existing tooling. Do not add OpenAPI
   generation or an interactive UI solely because an endpoint is being added;
   use Scalar only when requested or established by the project.
6. Add or update the appropriate unit, HTTP integration, and persistence
   integration tests; do not require every layer for every endpoint.
7. Run the relevant build and tests. Inspect generated OpenAPI when its
   generation or documentation changes. Investigate failures before concluding.
8. Report meaningful changes, compatibility decisions, verification results,
   and unresolved constraints.

## Reference Routing

For endpoint creation or structural refactoring, read all core references.
For a narrow change, read the core references governing the affected surfaces.
Review the security implications of every endpoint change; do not load
conditional references for features the task does not need.

| Reference | Read when |
|---|---|
| [Architecture](references/architecture.md) | **Core:** choosing slice structure, handler boundaries, mapping, or DI |
| [HTTP contracts](references/http-contracts.md) | **Core:** defining or changing routes, binding, responses, or compatibility |
| [Security](references/security.md) | **Core:** assessing access, data exposure, tenant boundaries, or request limits |
| [OpenAPI and Scalar](references/openapi.md) | The project uses OpenAPI or interactive API documentation, or documentation is in scope |
| [Testing](references/testing.md) | **Core:** selecting coverage and verifying endpoint behavior |
| [Validation](references/validation.md) | Requests have validation or normalization requirements |
| [Persistence](references/persistence.md) | An endpoint reads or writes persistent data |
| [Errors and observability](references/errors-observability.md) | Adding error infrastructure, dependencies, logging, metrics, or traces |
| [Performance and resilience](references/performance-resilience.md) | Collections, caching, outbound calls, retries, timeouts, or duplicate execution matter |

## Decisions That Require Clarification

Ask when the answer is not specified and materially affects implementation:

- Breaking public contracts, changing business rules, or choosing PUT/PATCH
  semantics that existing requirements do not resolve.
- Authentication scheme, authorization policy, resource ownership, tenant
  isolation, or intentionally public access.
- Persistence technology, new infrastructure, or package/framework migrations.
- Business limits, cache freshness, concurrency policy, idempotency guarantees,
  or background processing semantics.

Do not invent these decisions to fill gaps. Resolve ordinary implementation
details using this skill; state consequential assumptions.

## Completion Checklist

- Endpoints follow the established project architecture, or use vertical
  slices when no architecture is established; applicable contracts and
  validators follow the project's organization.
- Routing, DI lifetimes, binding, cancellation, and request pipeline behavior
  are correctly wired, not just implemented in an isolated handler.
- Applicable validation, access controls, data boundaries, and failure outcomes
  are exercised through the HTTP pipeline.
- When OpenAPI is used or in scope, it describes actual schemas, status codes,
  content types, and security requirements. When Scalar is used, it points to
  the intended document.
- Appropriate regression and boundary tests cover the change. New packages,
  layers, middleware, filters, and infrastructure have a concrete justification.
- Build and relevant tests have run successfully, or the blocking reason and
  unverified behavior are explicitly reported. Documentation-only work needs
  document/link checks, not an application build.
- No unrelated code, configuration, or user edits are overwritten.

## Output

Summarize the meaningful files or areas changed, contract/behavior effects,
tests and scenarios added, commands executed and their results, and any
unresolved decisions. Do not claim verification that was not performed.
