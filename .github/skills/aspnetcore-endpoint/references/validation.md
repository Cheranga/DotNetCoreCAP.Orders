# Request Validation

## Standard

- Use FluentValidation for new endpoints with request-validation requirements.
  Do not add a validator or package to endpoints that need no such validation.
- Use the core package and a dedicated `AbstractValidator<TRequest>` in the
  use-case folder. Register `IValidator<TRequest>` with an appropriate lifetime;
  scoped dependencies must not be captured by singleton validators.
- Invoke `ValidateAsync(request, cancellationToken)` explicitly before business
  operations, including when the current rules are synchronous.
- Do not use `FluentValidation.AspNetCore` auto-validation for Minimal APIs.
  Do not assume any framework validation feature invokes FluentValidation.
- If built-in validation is enabled on the target framework, account for its
  interaction with explicit validation; avoid duplicate or contradictory rules.

## Rules and Normalization

- Use `RuleFor`, `RuleForEach`, and built-in validators for ordinary constraints;
  use `Must` / `MustAsync` for actual custom requirements.
- Define required fields, lengths, ranges, collection bounds, and cross-field
  rules from the contract, not from guessed business policy.
- Use descriptive messages and stable field keys. Choose cascade behavior
  deliberately so dependent rules do not produce misleading duplicate errors.
- Nullable reference annotations alone do not establish runtime requiredness.
  Model absent required booleans/numbers deliberately when omission must differ
  from `false` or zero. Test the actual deserializer and binding behavior.
- Decide whether normalization happens before or after validation. For example,
  measuring the raw title before trimming differs from measuring the trimmed
  value. Preserve this order during refactoring.
- Do not trim passwords, tokens, signatures, or other values whose whitespace
  may be significant. Normalize only fields whose contract allows it.
- Share identical rules with small helpers or composed validators when useful.
  Keep per-request validators clear; do not introduce inheritance or request
  interfaces solely to remove a few lines.

## Request Versus Business Validation

- Request validation checks input shape and allowed values. Business logic
  enforces invariants, ownership, state transitions, and lifecycle rules.
- Validate before executing business operations, but do not use validators as
  a substitute for authorization.
- Avoid database calls for simple property checks. For asynchronous checks,
  propagate cancellation and avoid synchronous blocking.
- Existence/uniqueness checks are race-prone preconditions. Enforce uniqueness
  and concurrency at the persistence boundary too.
- Do not leak resource existence through validation errors. Decide the
  authorization/validation/lookup order where it affects observable behavior.

## HTTP Integration

- Return HTTP 400 with a `ValidationProblemDetails`-compatible field-error body
  for invalid request values. Use `TypedResults.ValidationProblem` or supported
  equivalent integration.
- Keep field keys and messages consistent between JSON responses and examples.
  Refactoring must not casually change casing, ordering guarantees, or messages
  that clients depend on.
- Missing bodies, malformed JSON, invalid route/query values, and unsupported
  media types can fail before a handler executes. Handle and test them through
  the framework pipeline, not only through validators.
- A shared validation filter is optional only when it provides meaningful
  duplication reduction and preserves async execution, cancellation, binding,
  errors, metadata, and validation order.

## Verification

Use [testing guidance](testing.md) to cover required/omitted/null values,
exact boundaries, cross-field rules, normalization order, and asynchronous
rules where present. Test representative HTTP validation failures as well as
isolated rules; do not add speculative constraints.
