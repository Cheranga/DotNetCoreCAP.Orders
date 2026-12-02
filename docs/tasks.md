# Order Management System Tasks

Track work by task ID. Mark a task complete only after its stated outcome is implemented and verified. Tasks are ordered
by dependency; complete earlier infrastructure and contract decisions before dependent implementation tasks.

The scope has changed to EF Core with DbUp and a reservation-based demo. Automated testing is deferred. Basic order and inventory flows and a duplicate fulfilled-event delivery have been exercised with the local emulator; further failure-path and concurrency verification remain.

## 1. Solution Foundation

- [x] **T001** Add `src/Orders.Api`, `src/Orders.Inventory.Service`, and `tests/Orders.Tests` to the solution.
- [x] **T002** Add `src/Orders.Contracts` for shared versioned event contracts and `src/Orders.Migrations` for DbUp
  scripts; wire required project references.
- [x] **T003** Set and verify `net10.0` across every project, then select compatible stable package versions for CAP,
  SQL Server, DbUp, FluentValidation, and Testcontainers.
- [x] **T004** Define configuration keys and local service ports for SQL Server and the Azure Service Bus emulator; keep
  credentials out of tracked configuration.
- [x] **T005** Configure the Azure Service Bus emulator for CAP with pre-created topic/subscriptions and
  `AutoProvision = false`; document container and Testcontainers constraints. Verified CAP publish/subscribe end to end
  using Podman Compose (Docker engine was unavailable).
- [x] **T006** Add container and Compose configuration for SQL Server and the Azure Service Bus emulator.
- [x] **T007** Add development-only environment configuration examples and ignore any local secret or override files.

## 2. Database and Migrations

- [x] **T008** Create the shared SQL Server database and separate `orders` and `inventory` schemas.
- [x] **T009** Configure the `Orders.Migrations` DbUp runner and migration journal.
- [x] **T009A** Provide a Compose migration container that waits for SQL Server's health check, runs once, and exits.
- [x] **T010** Align order and order-line tables with EF Core models, retaining only data needed for the revised demo.
- [x] **T011** Implement consumer idempotency for the reservation-based inventory model and tables. Replaying a fulfilled event was consumed successfully without repeating reservations or publishing another outcome.
- [x] **T012** Align DbUp scripts with the reservation-based design; stock seeding is no longer required.
- [ ] **T013** Run the migration entry point before applications start and document its execution order. The manual
  prerequisite is documented and the runner is verified; automatic application startup ordering remains for T049 when
  both service hosts exist.
- [x] **T014** Verify the DbUp runner applies scripts and can be rerun safely. Verified against a temporary SQL Server
  database; the dedicated migration test has been removed and automated testing is deferred.
- [x] **T014A** Align the order and reservation models with the revised scope, retaining an order status enum and
  `DateTimeOffset` timestamps.
- [x] **T014B** Align DbUp SQL migrations with the EF Core mappings, including enum and timestamp storage.
- [ ] **T014C** Implement EF Core data access with one context per service, sharing CAP transactions where publishing is
  required; do not use EF migrations. Implemented; transaction rollback verification remains.

## 3. Shared Contracts and CAP Configuration

- [x] **T015** Define versioned `OrderSubmitted`, `OrderFulfilled`, and `OrderRejected` event contracts in
  `Orders.Contracts` and assign stable CAP event names.
- [x] **T016** Configure CAP SQL Server storage for both services using the shared database and service-appropriate
  schema/table settings.
- [x] **T017** Configure CAP Azure Service Bus transport for the local emulator using environment-provided connection
  settings.
- [x] **T018** Configure local SQL Server and Azure Service Bus emulator connection settings through environment
  variables or local secret storage; keep cloud authentication and Azure deployment out of scope.
- [ ] **T019** Configure CAP retry and failed-message handling, and ensure dashboard exposure is limited to local
  development.
- [ ] **T020** Verify CAP outbox records and application data use the intended SQL Server database and transaction
  boundaries.

## 4. Order Management API

- [ ] **T021** Implement `POST /orders` and `GET /orders/{orderId}` as focused Minimal API slices with request and
  response contracts.
- [ ] **T022** Implement FluentValidation rules for customer ID, required order lines, maximum 50 lines, SKU format
  `ITEM-XXXXXX` with six ASCII digits, and quantity from 1 through 100.
- [x] **T023** Implement repeated-SKU rejection in the create-request validator.
- **T024** Removed from scope: client-provided idempotency keys are not required.
- [x] **T025** Persist a new order and its lines using EF Core.
- [ ] **T026** Publish `OrderSubmitted` through CAP's outbox in the same transaction as order creation.
- **T027** Removed from scope: idempotent client retries and `409` conflicts are not required.
- [x] **T028** Return `201 Created` with a usable `Location` for new orders.
- [ ] **T029** Implement order status lookup with `200 OK` for known IDs and `404 Not Found` for unknown IDs.
- [ ] **T030** Use typed results and ProblemDetails-compatible validation and application errors; keep both endpoints
  anonymous.
- [ ] **T031** Add accurate OpenAPI metadata for request fields, response schemas, and status codes.

## 5. Inventory Processing and Status Updates

- [x] **T032** Implement an Inventory Processing CAP consumer for `OrderSubmitted`.
- [ ] **T033** Validate event contents and ensure redelivery cannot create duplicate reservations or repeat business
  effects.
- [x] **T034** Apply the demo rule to the entire order before creating reservations: reject if any quantity exceeds 10.
- [ ] **T035** Fulfill an order when every quantity is at most 10; record all reservations in one transaction.
- [x] **T036** Reject the whole order when any quantity exceeds 10; do not create successful reservations for other
  items.
- [ ] **T037** Publish `OrderFulfilled` or `OrderRejected` reliably after inventory processing, with an explicit
  rejection reason.
- [ ] **T038** Implement order-service consumers that update status and final timestamps idempotently.
- [ ] **T039** Enforce valid status transitions so repeated or conflicting terminal events cannot overwrite a completed
  order outcome.

## 6. Testing (Deferred)

Automated testing will be discussed later; dedicated DbUp migration tests are not required. The following IDs are
retained for tracking and are not current implementation commitments.

- **T040–T046, T048** Deferred: decide future automated unit, persistence, HTTP, and messaging test scope later.
- [ ] **T047** Manually verify end-to-end publish, consume, reservation/rejection, status synchronization, and
  duplicate-delivery handling.

## 7. Local Run Experience

- [ ] **T049** Add Compose profiles or commands to start infrastructure, run migrations, and launch each application
  independently or together.
- [x] **T050** Add a SQL Server health check for the migration container's startup dependency. Application health checks remain out of scope.
- [ ] **T051** Document required local ports, development-only credentials, configuration variables, startup, logs, and
  shutdown.
- [ ] **T052** Verify the complete local workflow with Docker Compose and Podman Compose, including SQL Server and Azure
  Service Bus emulator containers.

## 8. Blog and Final Verification

The article draft is maintained in `docs/blog.md` alongside implementation; the tasks below remain open until their
sections are complete and verified.

- [ ] **T053** Write `docs/blog.md` introducing the scenario, architecture, and technology choices.
- [ ] **T054** Document CAP event flow, outbox behavior, schemas, DbUp migrations, and inventory transaction semantics
  in the article.
- [ ] **T055** Document local Azure Service Bus emulator setup, idempotency, retries, duplicate delivery, and failure
  handling.
- [ ] **T056** Include reproducible local run and manual demonstration instructions, plus demo limitations and future
  enhancements.
- [ ] **T057** Build the full solution and verify the agreed local demo scenarios; automated testing is deferred.
- [ ] **T058** Perform a final acceptance check: local services communicate through CAP, qualifying orders create
  reservations, orders containing a quantity above 10 are rejected without successful reservations, status lookup
  reports the final outcome, and duplicate events create no repeated business effects.
- [ ] **T059** Review the README and documentation links so a reader can find requirements, this task list, local setup
  instructions, and the companion article.
