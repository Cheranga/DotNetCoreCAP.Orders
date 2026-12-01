# Endpoint Security

## Establish Access Requirements

Assess security for every endpoint, including intentionally public ones.
Do not invent an authentication provider, permission model, or tenant policy.

- Determine whether access is anonymous, authenticated, policy-based,
  resource-owned, or tenant-scoped. Ask if requirements are missing.
- Use ASP.NET Core authentication and authorization policies, with
  `RequireAuthorization` at appropriate group/endpoint boundaries.
- Use `AllowAnonymous` only deliberately; understand inherited group policies
  and fallback authorization configuration.
- Authentication establishes identity; it does not grant access to any supplied
  resource ID. Verify ownership/permissions on the resource.
- Distinguish 401 challenges from 403 permission failures. Choose intentional
  existence concealment where needed and apply it consistently.
- Do not implement bespoke token validation, trust unvalidated claims, or store
  credentials in source/configuration examples.

## Resource and Tenant Boundaries

- Scope reads and writes to the authorized tenant/user, not merely by global ID.
- Derive tenant identity from trusted authentication/context, not an unchecked
  body field or caller-supplied header.
- Apply access boundaries to lists, exports, nested resources, batch operations,
  updates, and deletes as well as individual reads.
- Query filters can help but are not sufficient if raw queries or bypass paths
  escape them. Check the full access path.
- Do not reveal protected existence through validation, conflict errors, timing
  assumptions, logging accessible to clients, or OpenAPI examples.
- Include authorization/tenant dimensions in caches; do not leak private data
  through shared output or distributed caching.

## Input and Data Exposure

- Use explicit editable request contracts to prevent overposting.
- Parameterize database commands. Allowlist user-selected sort/filter identifiers
  rather than interpolating them into SQL or expressions unchecked.
- Do not log tokens, passwords, authorization headers, or full sensitive bodies.
  Return only fields the caller is entitled to see.
- For uploads, define size/type limits, use safe generated storage names, and
  treat content and claimed MIME types as untrusted. Do not use supplied paths.
- If accepting URLs for outbound calls, address SSRF, including redirect targets
  and private-network access. Do not add outbound fetching casually.
- Use platform secret/configuration facilities and least-privileged dependency
  credentials. Keep synthetic examples free of secrets.

## Browser and Transport Concerns

- CORS is a browser policy, not authorization. Configure only required origins,
  methods, and headers; do not combine arbitrary origins with credentials.
- Cookie-authenticated state changes require a CSRF strategy. Account for
  framework antiforgery behavior on form/upload endpoints for the target version;
  do not disable protection solely to bypass a failing request.
- Use HTTPS in deployed environments. Configure trusted proxies/forwarded
  headers deliberately before relying on scheme, host, or client-IP values.
- Apply request/body limits and rate limiting where needed. Choose partitioning
  and thresholds from requirements, not arbitrary business limits.
- Health, diagnostics, OpenAPI, and Scalar routes have their own exposure
  decisions; interactive documentation must not embed privileged credentials.

## Verification

Use the [HTTP test matrix](testing.md) to exercise actual policies: anonymous,
forbidden, allowed, wrong-owner, and cross-tenant calls where applicable.
Check that failures do not mutate data or expose protected information.
