# Order Management System Tasks

Track work by task ID. Mark a task complete only after its stated outcome is implemented and verified. Tasks are ordered by dependency; complete earlier infrastructure and contract decisions before dependent implementation tasks.

## 1. Solution Foundation

- [x] **T001** Add `src/Orders.Api`, `src/Orders.Inventory.Service`, and `tests/Orders.Tests` to the solution.
- [x] **T002** Add `src/Orders.Contracts` for shared versioned event contracts and `src/Orders.Migrations` for DbUp scripts; wire required project references.
- [x] **T003** Set and verify `net10.0` across every project, then select compatible stable package versions for CAP, SQL Server, DbUp, FluentValidation, and Testcontainers.
- [x] **T004** Define configuration keys and local service ports for SQL Server and the Azure Service Bus emulator; keep credentials out of tracked configuration.
- [x] **T005** Configure the Azure Service Bus emulator for CAP with pre-created topic/subscriptions and `AutoProvision = false`; document container and Testcontainers constraints. Verified CAP publish/subscribe end to end using Podman Compose (Docker engine was unavailable).
- [x] **T006** Add container and Compose configuration for SQL Server and the Azure Service Bus emulator.
- [x] **T007** Add development-only environment configuration examples and ignore any local secret or override files.

## 2. Database and Migrations

- [ ] **T008** Create the shared SQL Server database and separate `orders` and `inventory` schemas.
- [ ] **T009** Configure the `Orders.Migrations` DbUp runner and migration journal.
- [ ] **T010** Add order, order-line, idempotency, and event-processing tables with required keys, constraints, and indexes.
- [ ] **T011** Add inventory tables with SKU keys, available quantities, timestamps, and a constraint preventing negative stock.
- [ ] **T012** Add repeatable DbUp scripts to seed fixed sample SKUs and quantities.
- [ ] **T013** Run the migration entry point before applications start and document its execution order.
- [ ] **T014** Verify migrations can be applied repeatedly without duplicating seed data or damaging existing data.

## 3. Shared Contracts and CAP Configuration

- [ ] **T015** Define versioned `OrderSubmitted`, `OrderFulfilled`, and `OrderRejected` event contracts in `Orders.Contracts` and assign stable CAP event names.
- [ ] **T016** Configure CAP SQL Server storage for both services using the shared database and service-appropriate schema/table settings.
- [ ] **T017** Configure CAP Azure Service Bus transport for the local emulator using environment-provided connection settings.
- [ ] **T018** Configure local SQL Server and Azure Service Bus emulator connection settings through environment variables or local secret storage; keep cloud authentication and Azure deployment out of scope.
- [ ] **T019** Configure CAP retry and failed-message handling, and ensure dashboard exposure is limited to local development.
- [ ] **T020** Verify CAP outbox records and application data use the intended SQL Server database and transaction boundaries.

## 4. Order Management API

- [ ] **T021** Implement `POST /orders` and `GET /orders/{orderId}` as focused Minimal API slices with request and response contracts.
- [ ] **T022** Implement FluentValidation rules for customer ID, required order lines, maximum 50 lines, non-empty SKU, and quantity from 1 through 100.
- [ ] **T023** Implement repeated-SKU rejection in the create-request validator and cover it with unit and HTTP tests.
- [ ] **T024** Use the `Idempotency-Key` request header and require it on order creation.
- [ ] **T025** Persist a new order and its idempotency key with uniqueness enforced by SQL Server.
- [ ] **T026** Publish `OrderSubmitted` through CAP's outbox in the same transaction as order creation.
- [ ] **T027** Return the stored order result when a client repeats a submission with the same idempotency key; return `409 Conflict` if that key is reused with a different request body.
- [ ] **T028** Return `201 Created` with a usable `Location` for new orders, and return the documented response for idempotent repeats.
- [ ] **T029** Implement order status lookup with `200 OK` for known IDs and `404 Not Found` for unknown IDs.
- [ ] **T030** Use typed results and ProblemDetails-compatible validation and application errors; keep both endpoints anonymous.
- [ ] **T031** Add accurate OpenAPI metadata for request fields, idempotency header, response schemas, and status codes.

## 5. Inventory Processing and Status Updates

- [ ] **T032** Implement an Inventory Processing CAP consumer for `OrderSubmitted`.
- [ ] **T033** Validate event contents and record consumed event IDs in a processed-events table with a uniqueness constraint so redelivery cannot repeat business effects.
- [ ] **T034** Implement an atomic inventory transaction that checks all requested SKUs and quantities before decrementing any stock.
- [ ] **T035** Fulfill an order only when every SKU has sufficient stock; decrement every line in the same transaction.
- [ ] **T036** Reject the whole order when any SKU is missing or insufficient, and verify no stock changes on rejection.
- [ ] **T037** Publish `OrderFulfilled` or `OrderRejected` reliably after inventory processing, with an explicit rejection reason.
- [ ] **T038** Implement order-service consumers that update status and final timestamps idempotently.
- [ ] **T039** Enforce valid status transitions so repeated or conflicting terminal events cannot overwrite a completed order outcome.

## 6. Unit and Integration Tests

- [ ] **T040** Add unit tests in `Orders.Tests` for request validation boundaries and duplicate-SKU rejection.
- [ ] **T041** Add unit tests for inventory exact-stock, sufficient-stock, insufficient-stock, missing-SKU, and multi-line atomic outcomes.
- [ ] **T042** Add unit tests for order status transitions and idempotency-key behavior, including `409 Conflict` when a key is reused with a different body.
- [ ] **T043** Add Testcontainers SQL Server fixtures in `Orders.Tests` that apply DbUp migrations to isolated test databases.
- [ ] **T044** Add persistence tests for uniqueness, constraints, transaction rollback, and unchanged inventory after rejection.
- [ ] **T045** Add HTTP integration tests for creation, `Location`, idempotent repeats, key/payload conflict (`409`), validation failures including duplicate SKUs, status lookup, and missing orders.
- [ ] **T046** Add a messaging integration fixture for the Azure Service Bus emulator, using Testcontainers if supported by the selected emulator image and test environment.
- [ ] **T047** Verify end-to-end publish, consume, fulfillment/rejection, status synchronization, and duplicate-delivery handling.
- [ ] **T048** Ensure integration tests isolate mutable state and clearly report unavailable container prerequisites rather than silently substituting in-memory behavior.

## 7. Local Run Experience

- [ ] **T049** Add Compose profiles or commands to start infrastructure, run migrations, and launch each application independently or together.
- [ ] **T050** Add application health endpoints and verify reliable local startup without a SQL Server container health check.
- [ ] **T051** Document required local ports, development-only credentials, configuration variables, startup, logs, health checks, and shutdown.
- [ ] **T052** Verify the complete local workflow with Docker Compose and Podman Compose, including SQL Server and Azure Service Bus emulator containers.

## 8. Blog and Final Verification

- [ ] **T053** Write `docs/blog.md` introducing the scenario, architecture, and technology choices.
- [ ] **T054** Document CAP event flow, outbox behavior, schemas, DbUp migrations, and inventory transaction semantics in the article.
- [ ] **T055** Document local Azure Service Bus emulator setup, idempotency, retries, duplicate delivery, and failure handling.
- [ ] **T056** Include reproducible local run and Testcontainers test instructions, plus demo limitations and future enhancements.
- [ ] **T057** Run the full solution build and all unit and integration test projects; resolve failures or document infrastructure-dependent limitations.
- [ ] **T058** Perform a final acceptance check: local services communicate through CAP, successful orders decrement stock atomically, insufficient-stock orders leave stock unchanged, status lookup reports the final outcome, and duplicate requests/events create no repeated business effects.
- [ ] **T059** Review the README and documentation links so a reader can find requirements, this task list, local setup instructions, and the companion article.
