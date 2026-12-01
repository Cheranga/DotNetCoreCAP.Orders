# Architecture and Endpoint Organization

## Project Architecture

- Follow the architecture and naming conventions established by the project.
  Inspect representative code before deciding where and how an endpoint fits.
- Do not reorganize existing code unless requested.
- When the project has no established architecture for the requested work,
  prefer vertical slices grouped by business capability and individual endpoint
  use case.

## Vertical Slice Defaults

When using vertical slices:

- Give each use case its own folder. A resource area such as `Todos` is not
  the single endpoint folder for all CRUD operations.
- Colocate the endpoint, request, validator, and use-case-specific response
  or operation logic. Do not create empty files or folders for unused layers.
- Keep genuinely shared contracts, helpers, and route-group mapping in the
  capability root. Share only across real consumers, not hypothetical ones.
- Place domain abstractions in the domain boundary and infrastructure
  implementations in the infrastructure boundary when those concerns exist.
  Do not create domain/infrastructure projects merely to satisfy a diagram.

Example layout, not a requirement to implement every operation:

```text
Todos/
  TodoEndpoints.cs
  TodoResponse.cs
  Create/
    CreateTodoEndpoint.cs
    CreateTodoRequest.cs
    CreateTodoRequestValidator.cs
  List/
    ListTodosEndpoint.cs
  GetById/
    GetTodoByIdEndpoint.cs
  Update/
    UpdateTodoEndpoint.cs
    UpdateTodoRequest.cs
    UpdateTodoRequestValidator.cs
```

Choose meaningful names. For new types, prefer namespaces matching their
folders. Moving existing public types during refactoring need not change
their namespaces or source compatibility.

## Mapping and Handlers

- Prefer a focused endpoint mapping class with a clearly named mapping method,
  following the project's established style. Keep application startup focused
  on configuration and composition.
- Use `MapGroup` for related route prefixes, tags, and shared policies; map each
  use case exactly once. Be deliberate about inherited group metadata.
- Prefer a named handler over a large inline lambda. Keep the handler focused
  on binding, validation, invoking the operation, and translating outcomes.
- Use `TypedResults` and typed result unions where practical. Describe runtime
  results accurately; metadata alone cannot enforce response behavior.
- Simple operations may use an injected store or `DbContext` directly. Extract
  complex business workflows into testable components, not a mandatory service
  layer around every endpoint.
- Add XML documentation to created classes, methods, and public contracts.
  Explain purpose, parameters, and results; keep implementation comments for
  non-obvious decisions.

See [HTTP contracts](http-contracts.md) and [OpenAPI](openapi.md) for response
and documentation details.

## Dependencies and Domain Boundaries

- Use handler parameter injection or constructor injection. Make ambiguous
  service/body bindings explicit with supported binding attributes.
- Use scoped lifetimes for request-scoped dependencies such as `DbContext`.
  Do not capture them in singleton services or startup-time closures.
- Singletons must be thread-safe. Do not introduce static mutable request data.
- Keep domain models independent of HTTP and enforce business invariants at the
  domain/persistence boundary, not only in request validators.
- Prefer records for immutable contracts and value objects. Choose entity types
  by identity and lifecycle; do not force EF Core entities into records.
- Use the Options pattern for related configuration, validating required options
  at startup when supported. Do not hide missing required values behind defaults.
- Do not introduce MediatR. Ask before adding a messaging framework. Avoid
  generic repositories or mapping frameworks without a concrete benefit.

## Cross-Cutting Concerns

- Use middleware for application-wide concerns such as exception handling.
- Use endpoint filters only for concrete endpoint-level concerns with meaningful
  reuse; do not replace two readable handlers with a reflection-heavy framework.
- Register and order authentication, authorization, exception handling, rate
  limiting, and other middleware deliberately. Account for supported automatic
  middleware behavior; add explicit configuration when ordering matters.
- Preserve group policies and existing pipeline behavior during scoped changes.
- Do not create extra layers, filters, middleware, or new packages solely because
  these techniques are mentioned in this skill.

## Publishing Constraints

- If trimming or Native AOT is required, check binding, JSON serialization,
  validator discovery, and OpenAPI/library compatibility for that publishing
  mode. Use supported generators or explicit registrations where needed.
- Build/test success in the ordinary development host does not prove trimmed
  or AOT publishing succeeds. Run the applicable publish verification when
  deployment configuration is part of the task; do not enable it incidentally.
