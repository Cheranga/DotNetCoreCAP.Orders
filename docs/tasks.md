# Order Management System Tasks

Track work by task ID. Mark a task complete only after its stated outcome is implemented and verified. Task sections
roughly follow implementation dependencies, but incomplete verification does not prevent independent work from proceeding.

The scope has changed to EF Core with DbUp, separate service databases, and simulated stock availability. Focused decision and status-transition tests are included; broader automated testing is deferred. Basic order and inventory flows and a duplicate fulfilled-event delivery were exercised before the database split; end-to-end verification of the new replenishment flow, failure paths, and concurrency remain.

## 1. Solution Foundation

- [x] **T001** Add `src/Orders.Api`, `src/Orders.Inventory.Service`, and `tests/Orders.Tests` to the solution.
- [x] **T002** Add `src/Orders.Contracts` for shared versioned event contracts and separate `Orders.Migrations` and
  `Inventory.Migrations` projects for service-specific DbUp scripts; wire required project references.
- [x] **T003** Set and verify `net10.0` across every project, then select compatible stable package versions for CAP,
  SQL Server, DbUp, FluentValidation, and Testcontainers.
- [x] **T004** Define configuration keys and local service ports for SQL Server and the Azure Service Bus emulator; keep
  credentials out of tracked configuration.
- [ ] **T005** Configure the Azure Service Bus emulator for CAP with pre-created topics, subscriptions, and rules and
  `AutoProvision = false`; document container and Testcontainers constraints. The updated topology requires an emulator
  restart and effective-rule and end-to-end verification.
- [x] **T006** Add container and Compose configuration for SQL Server and the Azure Service Bus emulator.
- [x] **T007** Add development-only environment configuration examples and ignore any local secret or override files.

## 2. Database and Migrations

- [x] **T008** Create separate orders and inventory SQL Server databases with their respective schemas.
- [x] **T009** Configure separate `Orders.Migrations` and `Inventory.Migrations` DbUp runners with independent journals.
- [x] **T009A** Provide Compose migration containers that wait for SQL Server's health check, run once, and exit.
- [x] **T010** Align order and order-line tables with EF Core models, retaining only data needed for the revised demo.
- [x] **T011** Implement the reservation-based inventory consumer's processed-event record and transactional duplicate
  handling. Replaying one fulfilled event did not repeat reservations or publish another outcome; broader duplicate and
  concurrency verification remains under T033 and T047.
- [x] **T012** Align DbUp scripts with the reservation-based design; stock seeding is no longer required.
- [ ] **T013** Ensure migrations complete before applications start and document execution order. Compose starts the
  migration containers after SQL Server is healthy, and the host-run prerequisite is documented; automatic application
  startup ordering remains for T049.
- [x] **T014** Verify the DbUp runner applies scripts and can be rerun safely. Verified against a temporary SQL Server
  database for each service after the split; the dedicated migration test has been removed and automated testing is deferred.
- [x] **T014A** Align the order and reservation models with the revised scope, retaining an order status enum and
  `DateTimeOffset` timestamps.
- [x] **T014B** Align DbUp SQL migrations with the EF Core mappings, including enum and timestamp storage.
- [ ] **T014C** Implement EF Core data access with one context per service, sharing CAP transactions where publishing is
  required; do not use EF migrations. Implemented; transaction rollback verification remains.

## 3. Shared Contracts and CAP Configuration

- [x] **T015** Define `OrderSubmitted`, `OrderAwaitingStock`, `OrderFulfilled`, and `OrderRejected` contracts in the `V1` namespace.
  CAP event names match the contract type names for custom producer routing and are not independently versioned.
- [x] **T016** Configure CAP SQL Server storage for each service using its own database and service-appropriate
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
  response contracts. Implemented; final HTTP contract verification remains.
- [ ] **T022** Implement FluentValidation rules for customer ID, required order lines, maximum 50 lines, SKU format
  `ITEM-XXXXXX` with six ASCII digits, and quantity from 1 through 100. Implemented; final HTTP boundary verification
  remains.
- [x] **T023** Implement repeated-SKU rejection in the create-request validator.
- **T024** Removed from scope: client-provided idempotency keys are not required.
- [x] **T025** Persist a new order and its lines using EF Core.
- [ ] **T026** Publish `OrderSubmitted` through CAP's outbox in the same transaction as order creation.
- **T027** Removed from scope: idempotent client retries and `409` conflicts are not required.
- [x] **T028** Return `201 Created` with a usable `Location` for new orders.
- [ ] **T029** Implement order status lookup with `200 OK` for known IDs and `404 Not Found` for unknown IDs.
  Implemented and previously exercised; final verification against the current implementation remains.
- [ ] **T030** Use typed results and ProblemDetails-compatible validation and application errors; keep both endpoints
  anonymous.
- [ ] **T031** Add accurate OpenAPI metadata for request fields, response schemas, and status codes.

## 5. Inventory Processing and Status Updates

- [x] **T032** Implement an Inventory Processing CAP consumer for `OrderSubmitted`.
- [ ] **T033** Validate event contents and ensure redelivery cannot create duplicate reservations or repeat business
  effects. Implemented; rejected-event replay, concurrent redelivery, and failure-path verification remain.
- [x] **T034** Apply the demo rule to the entire order before creating reservations: reject if any quantity exceeds 10.
- [ ] **T035** Fulfill an order when every quantity is at most 10 and simulated stock is available; record all reservations in one transaction.
- [x] **T036** Reject the whole order when any quantity exceeds 10; do not create successful reservations for other
  items.
- [ ] **T037** Publish `OrderAwaitingStock`, `OrderFulfilled`, or `OrderRejected` reliably after inventory processing, with an explicit rejection reason.
- [ ] **T037A** Publish an internal replenishment event for simulated shortages and log it from a separate CAP group;
  no real stock order or automatic resumption is performed. Implemented; end-to-end verification remains.
- [ ] **T038** Implement order-service consumers that update status and final timestamps idempotently.
- [ ] **T039** Enforce valid status transitions so repeated or conflicting terminal events cannot overwrite a completed
  order outcome.

## 6. Testing

Focused unit tests cover inventory decisions and order-status transitions. Broader automated testing will be discussed later; dedicated DbUp migration tests are not required. The following IDs are
retained for tracking and are not current implementation commitments.

- **T040–T046, T048** Deferred: decide future automated unit, persistence, HTTP, and messaging test scope later.
- [ ] **T047** Manually verify end-to-end publish, consume, reservation/rejection, simulated replenishment, status synchronization, and
  duplicate-delivery handling.

## 7. Local Run Experience

- [ ] **T049** Containerize the order API and inventory service and add Compose commands or configuration to start
  infrastructure, run migrations, and launch each application independently or together, with migration completion
  ordered before application startup.
- [x] **T050** Add a SQL Server health check for the migration container's startup dependency. Application health checks remain out of scope.
- [ ] **T051** Document required local ports, development-only credentials, configuration variables, startup, logs, and
  shutdown.
- [ ] **T052** Verify the complete local workflow with Podman Compose or Docker Compose, including SQL Server, Azure
  Service Bus emulator, migrations, and both application containers.

## 8. Blog and Final Verification

The article draft is maintained in `docs/blog.md` alongside implementation. T053–T056 have draft content and remain open
until the relevant sections are complete, verified, and publication-ready.

- [ ] **T053** Write `docs/blog.md` introducing the scenario, architecture, and technology choices.
- [ ] **T054** Document CAP event flow, outbox behavior, schemas, DbUp migrations, and inventory transaction semantics
  in the article.
- [ ] **T055** Document local Azure Service Bus emulator setup, idempotency, retries, duplicate delivery, and failure
  handling.
- [ ] **T056** Include reproducible local run and manual demonstration instructions, plus demo limitations and future
  enhancements.
- [ ] **T057** Build the full solution and verify the agreed local demo scenarios; broader automated testing is deferred.
- [ ] **T058** Perform a final acceptance check: local services communicate through CAP, eligible orders create
  reservations when stock is available, simulated shortages generate a replenishment log and waiting status,
  orders containing a quantity above 10 are rejected without successful reservations, and duplicate events create no repeated business effects.
- [ ] **T059** Review the README and documentation links so a reader can find requirements, this task list, local setup
  instructions, and the companion article.
