# Errors and Observability

## Error Contract

- Use ProblemDetails for application-controlled API errors and
  ValidationProblemDetails-compatible bodies for field validation failures.
- Distinguish invalid input, absence, forbidden access, business conflict,
  transient dependency failure, and unexpected failure.
- Use safe, actionable titles/details and stable extension/error codes only
  when clients need them. Do not return exception text, stack traces, SQL,
  tokens, or internal identifiers as public diagnostics.
- Never hide failure behind an empty list, default object, successful status,
  or broad catch that discards the cause.
- Status/content-type behavior must agree with [HTTP contracts](http-contracts.md)
  and [OpenAPI](openapi.md).

## Pipeline Integration

- For new application-wide infrastructure, prefer supported `AddProblemDetails`,
  exception handling, and `IExceptionHandler` integration where available on
  the target framework.
- Use appropriate status-code handling for bodyless API errors where needed.
  Registration alone does not guarantee every framework-generated failure is
  written as ProblemDetails.
- Binding errors, constrained route misses, authorization challenges, unsupported
  media types, and rate-limit responses may occur outside the handler. Verify
  their real behavior and customize centrally only within the requested scope.
- Preserve important authentication headers and protocol semantics when
  customizing error bodies. Do not rewrite redirects or non-API content blindly.
- Check content negotiation and the available problem writer; test actual
  clients/Accept headers where relevant.
- Do not convert caller cancellation or a disconnected request into an arbitrary
  500 response. Distinguish caller cancellation from server/dependency timeouts.
- Do not try to rewrite an already-started streaming response.

## Logging

- Use structured `ILogger` templates with meaningful operation/context fields.
  Do not interpolate entire objects or request bodies into logs.
- Log unexpected failures at the responsible boundary with diagnostic context.
  Avoid duplicate logs at handler, service, and middleware layers.
- Expected validation/not-found outcomes are not automatically error-level events.
- Propagate trace/correlation context using supported infrastructure; never trust
  arbitrary supplied values without appropriate handling.
- Separate diagnostic details from the client-visible error. Handle tenant/user
  identifiers according to data-handling requirements.

## Metrics, Traces, and Health

- Use existing platform diagnostics and `Activity` / `Meter` or supported
  OpenTelemetry integration when observability setup is in scope.
- Measure meaningful latency, failure, and dependency behavior. Avoid high-cardinality
  labels such as resource IDs, raw URLs, user IDs, or exception messages.
- Do not add telemetry packages/exporters without a concrete requirement.
- Separate readiness from liveness when health endpoints are requested. A
  dependency outage does not necessarily mean the process must restart.
- Limit health/diagnostic exposure and never return credentials or detailed
  infrastructure state to an untrusted caller.

## Verification

Exercise expected errors and unexpected dependency failures through HTTP tests.
Verify status, safe problem shape, required headers, and absence of success-shaped
fallbacks. Test relevant production-mode behavior; Development exception output
is not proof of a safe deployed API.
