# OpenAPI and Scalar (When Applicable)

Use this guidance when the project already has OpenAPI or interactive API
documentation, or when the task explicitly includes API documentation. Do not
add OpenAPI generation or an interactive UI solely because an endpoint is
being added or changed.

## Generation and Interactive Documentation

- Follow the project's existing generator and document-routing setup. When
  introducing API documentation is explicitly in scope and no setup exists,
  choose a compatible generator; prefer built-in
  `Microsoft.AspNetCore.OpenApi` when supported by the target .NET version.
  Confirm APIs against the installed version rather than copying a snippet
  from another release.
- Register document-generation services and map the document route only when
  documentation is in scope. `AddOpenApi` / `MapOpenApi` are the built-in
  integration points on supported versions.
- Add an interactive UI only when requested or already part of the project.
  Follow the existing UI choice; use Scalar only when it is the project's
  convention or is explicitly selected. Map `MapScalarApiReference` with the
  intended document URL/name and path when Scalar is used.
- Scalar is a viewer, not an OpenAPI generator or authorization mechanism.
  Verify the document route independently of the UI route.
- If host-level documentation already exists, integrate new endpoint metadata
  without incidental replacement of unrelated tooling. A requested documentation
  migration should apply this standard end to end.
- For a new documentation setup, expose documentation in Development by
  default. Production exposure, audience, and access controls require an
  explicit decision.

## Endpoint Metadata

- Add a unique `WithName`, concise `WithSummary`, useful `WithDescription`, and
  capability tags, which can be inherited from a route group.
- Typed results can infer success metadata. Add explicit `Produces<T>`,
  `ProducesProblem`, and `ProducesValidationProblem` where necessary to fully
  describe actual outcomes; avoid redundant/conflicting response entries.
- Document binding sources, requiredness, defaults, nullability, formats, enums,
  request content types, pagination, and important headers such as `Location`
  or `ETag`.
- Describe errors returned by validation, authorization, filters, and middleware,
  not just explicit handler branches, when applicable.
- For asynchronous accepted operations, document status polling or completion
  semantics rather than implying a 202 response completes the operation.
- XML comments improve source documentation but do not automatically appear in
  every OpenAPI configuration. Verify support and the generated result.

## Examples and Transformers

- Include representative, deterministic requests, success responses, and
  meaningful errors where they improve understanding.
- Use synthetic identifiers and data; never include credentials or personal
  production records. Match runtime JSON naming and serialization.
- Use supported operation/schema/document transformers where generation needs
  customization. Scope transformations by endpoint/schema metadata, not brittle
  assumptions about every operation having the same request or responses.
- Confirm generated schemas and referenced components rather than constructing
  duplicate hand-maintained schema definitions.
- OpenAPI model APIs and namespaces differ by package version. Verify installed
  types before implementing examples or transformations.

## Security and UI Configuration

- Define appropriate security schemes and per-operation requirements that match
  runtime policies. A scheme definition alone does not secure an endpoint.
- Do not apply a global requirement that incorrectly marks anonymous operations
  as secured. Account for group authorization and endpoint overrides.
- Configure interactive OAuth flows only when requested, with appropriate
  public-client/PKCE behavior. Never embed client secrets or production tokens.
- Treat UI settings, document access, CSP, and hosted assets as deployment
  decisions; do not weaken API authorization or CORS to make "try it" work.

## Verification

- Generate/fetch the actual document in the relevant environment. Check paths,
  methods, operation IDs, tags, parameters, request bodies, response schemas,
  status/content types, examples, and security requirements.
- Verify Scalar serves successfully and resolves the intended document URL,
  including configured prefixes, multiple documents, or reverse-proxy path bases.
- Use HTTP integration tests for important contract metadata and transformer
  behavior. Test representative structural fields instead of snapshotting every
  incidental generator detail.
- A successful application build does not prove OpenAPI generation works:
  transformers and schema generation may fail only when the document is requested.
