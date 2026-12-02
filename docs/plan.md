# Order Management System Implementation Plan

## Goal

Build a production-like, locally runnable order management demo using .NET 10, DotNetCore.CAP, Azure Service Bus, SQL Server, DbUp, and Docker or Podman.

The implementation will demonstrate reliable event-driven communication with CAP's outbox pattern and will be accompanied by a complete blog article.

## Confirmed Requirements

- Order lifecycle:
  - `Created`
  - `Fulfilled`
  - `Rejected`
- Insufficient stock rejects the entire order atomically.
- The Order Management API exposes:
  - `POST /orders`
  - `GET /orders/{orderId}`
- The create request contains:
  - Customer ID
  - A list of SKU and quantity order lines
- Request limits:
  - At least one order line
  - Maximum 50 distinct SKU lines
  - Between 1 and 100 units per line
- Duplicate SKU lines in a create request are rejected as validation errors.
- Reusing an idempotency key with the same request returns the original order; reusing it with a different request returns `409 Conflict`.
- SQL Server runs in Docker or Podman.
- Azure Service Bus runs through the Azure Service Bus emulator container for local development.
- Initial inventory is seeded by DbUp.
- APIs are anonymous for the local demo.
- Client-provided idempotency keys prevent duplicate order submission.
- CAP event handlers de-duplicate repeated delivery.
- Testcontainers .NET provides integration test infrastructure.
- Local container configuration uses connection strings supplied outside source control.
- Azure deployment and Managed Identity configuration are out of scope; the solution is local-only.
- Delivery includes:
  - Runnable source code
  - Docker or Podman Compose configuration
  - Test projects
  - A complete companion blog article

## Solution Structure

The solution already contains these projects:

- `src/Orders.Api`
  - Minimal API host for order creation and status lookup
  - SQL Server persistence and CAP publisher/consumer configuration
- `src/Orders.Inventory.Service`
  - Inventory processing service, CAP event consumer, and inventory persistence
- `tests/Orders.Tests`
  - Unit, HTTP, persistence, and end-to-end integration tests

`Orders.Api` explicitly targets .NET 10. Set and verify the same target framework for the inventory service, tests, and any added projects.

Add only the supporting projects needed by the implementation:

- `src/Orders.Contracts`
  - Versioned event contracts shared by the API and inventory service
- `src/Orders.Migrations`
  - DbUp runner and scripts for both schemas in the shared database
- `deploy/compose.yaml`
  - Local SQL Server and Azure Service Bus emulator infrastructure
- `deploy/servicebus/Config.json`
  - Emulator namespace, CAP topic, and consumer-group subscriptions
- `deploy/.env.example` and `deploy/README.md`
  - Local-only environment settings and container instructions
- `docs/blog.md`
  - Companion article describing the implementation

## 1. Establish the Solution and Development Environment

- [x] Add a .NET 10 solution containing `Orders.Api`, `Orders.Inventory.Service`, and `Orders.Tests`.
- [x] Add `Orders.Contracts` and `Orders.Migrations` projects and their required project references.
- [x] Select stable, maintained NuGet versions compatible with .NET 10 and pin patched transitive dependencies.
- [ ] Use .NET configuration providers for environment-specific settings.
- [x] Define local-only service names and ports.
- [ ] Add health endpoints for both services.
- [x] Add container definitions for SQL Server and the Azure Service Bus emulator.
- [x] Add Docker and Podman Compose instructions; the complete infrastructure stack was run and checked with Podman Compose.
- [ ] Ensure the services can run independently and communicate only through the configured transport.

## 2. Build Database Infrastructure

- [ ] Create separate `orders` and `inventory` schemas in a shared SQL Server database.
- [ ] Add DbUp projects for each service.
- [ ] Add journal tables and migration execution order.
- [ ] Create order tables with server-generated identifiers and timestamps.
- [ ] Create inventory tables for SKU, quantity, and timestamps.
- [ ] Add constraints preventing negative inventory quantities.
- [ ] Add indexes for order lookup and event idempotency records.
- [ ] Seed fixed demo inventory SKUs and quantities through DbUp.
- [ ] Do not let application startup silently apply migrations; DbUp executes migrations first.
- [ ] Ensure migration startup is repeatable and safe for existing databases.

## 3. Configure DotNetCore.CAP

- [ ] Use SQL Server as CAP's storage provider.
- [ ] Use Azure Service Bus as CAP's message transport.
- [ ] Store CAP outbox records in the SQL Server database.
- [ ] Configure CAP's broker connection for local emulator usage.
- [x] Preconfigure the emulator's `cap` topic and versioned consumer-group subscriptions; set CAP `AutoProvision` to `false` because its management client does not target the emulator's non-default management port.
- [x] Define local emulator and SQL Server settings through environment variables; do not add cloud authentication.
- [ ] Keep secrets out of source control and use environment variables or secret managers.
- [ ] Define explicit event names and versioned contract namespaces.
- [ ] Configure retry and failure behavior suitable for a demo.
- [ ] Verify that CAP dashboard exposure is disabled or access-controlled outside local development.

## 4. Implement Order Management API

- [ ] Implement vertical slices for create order and get order status.
- [ ] Use immutable request and response records.
- [ ] Add `CreateOrderRequestValidator` using FluentValidation.
- [ ] Validate:
  - Customer ID is present
  - At least one order line exists
  - No more than 50 order lines exist
  - SKU is present
  - Quantity is between 1 and 100
  - No SKU appears more than once
- [ ] Define a stable idempotency-key HTTP header (`Idempotency-Key`).
- [ ] Require the idempotency key on `POST /orders`.
- [ ] Store the key and the resulting order ID with a unique constraint.
- [ ] Return the same order result for a repeated key.
- [ ] Return `201 Created` with `Location: /orders/{orderId}` for a new order.
- [ ] Publish `OrderSubmitted` through the CAP outbox in the same database transaction as order creation.
- [ ] Return `200 OK` for existing order lookups.
- [ ] Return `404 Not Found` for unknown order IDs.
- [ ] Use typed results and ProblemDetails for application-controlled errors.
- [ ] Keep the endpoints anonymous.
- [ ] Add OpenAPI metadata for request, response, headers, and status codes.

## 5. Implement Inventory Processing

- [ ] Implement a CAP consumer for `OrderSubmitted`.
- [ ] Record consumed event identifiers in a processed-events table with a uniqueness constraint for de-duplication.
- [ ] Validate that the event's order ID and lines are well formed.
- [ ] Execute all stock checks and decrements in one SQL transaction.
- [ ] Check every requested SKU and quantity before changing any stock.
- [ ] Reject the entire order if any line has insufficient stock.
- [ ] Return stock unchanged for rejected orders.
- [ ] Publish `OrderFulfilled` after all inventory updates succeed.
- [ ] Publish `OrderRejected` with an explicit insufficient-inventory reason.
- [ ] Ensure repeated event delivery does not decrement stock or publish duplicate status changes.
- [ ] Define the outbox publication boundary for inventory and status events.

## 6. Implement Status Synchronization

- [ ] Subscribe to `OrderFulfilled` and `OrderRejected` in the Order Management API.
- [ ] Update the order status atomically.
- [ ] Apply a status update only when the current status is `Created`; once an order is `Fulfilled` or `Rejected`, further status events are acknowledged without changing the stored outcome.
- [ ] Maintain timestamps for creation and final status.
- [ ] Keep `Created` as the initial status before fulfillment or rejection is known.

## 7. Integration and Test Coverage

### Unit tests

- [ ] Validate required and boundary values for create-order requests.
- [ ] Test duplicate SKU lines are rejected as validation errors.
- [ ] Test all inventory combinations:
  - Exact stock available
  - Stock exceeds demand
  - One line insufficient
  - Multiple lines, including one insufficient
  - Zero or negative quantities
- [ ] Test state transitions and terminal status behavior.
- [ ] Test idempotency key resolution.

### HTTP integration tests

- [ ] Create an order and verify `201`, response shape, and `Location`.
- [ ] Repeat a submission with the same idempotency key and verify the same order.
- [ ] Reuse an idempotency key with a different request and verify `409 Conflict`.
- [ ] Verify malformed, missing, and out-of-range requests return validation problem responses.
- [ ] Retrieve a created order and verify status.
- [ ] Retrieve an unknown order and verify `404`.

### Persistence integration tests

- [ ] Run SQL Server through Testcontainers.
- [ ] Apply DbUp scripts to isolated databases or schemas.
- [ ] Verify constraints, indexes, uniqueness, and transaction rollback.
- [ ] Verify inventory is unchanged after a rejected order.
- [ ] Verify inventory decrements atomically after fulfillment.

### Messaging integration tests

- [ ] Run the Azure Service Bus emulator in Testcontainers or a dedicated integration fixture where supported.
- [ ] Verify `OrderSubmitted` publication and inventory consumption.
- [ ] Verify `OrderFulfilled` or `OrderRejected` is published after processing.
- [ ] Verify repeated event delivery is de-duplicated.
- [ ] Verify repeated order submission is de-duplicated across the HTTP and broker boundaries.

## 8. Local Operations

- [ ] Provide one command for migrations and database startup.
- [ ] Provide one command or Compose profile for the complete local stack.
- [ ] Document emulator configuration and required local ports.
- [ ] Document SQL Server credentials using development-only values.
- [ ] Document container startup, logs, service health, and shutdown.
- [ ] Verify the same behavior through Docker and Podman where available.

## 9. Blog Article

Create `docs/blog.md` with:

- [ ] Introduction to the order and inventory scenario.
- [ ] Architecture and component overview.
- [ ] DotNetCore.CAP and outbox pattern explanation.
- [ ] SQL Server schema and isolation design.
- [ ] DbUp migration and seed script walkthrough.
- [ ] Azure Service Bus emulator local setup.
- [ ] Order API implementation and HTTP contracts.
- [ ] Inventory processing and atomic stock behavior.
- [ ] Idempotency and duplicate delivery handling.
- [ ] Docker and Podman local execution guide.
- [ ] Testcontainers integration test walkthrough.
- [ ] Failure modes, retries, and trade-offs.
- [ ] Limitations of the demo and future enhancements.

## 10. Acceptance Criteria

- [ ] The solution builds on .NET 10.
- [ ] SQL Server and the Azure Service Bus emulator run through containers.
- [ ] Both applications start independently.
- [ ] DbUp creates schemas and seeded inventory repeatably.
- [ ] `POST /orders` creates an order and publishes `OrderSubmitted` reliably.
- [ ] A valid order is fulfilled and inventory is decremented atomically.
- [ ] An order with insufficient inventory is rejected without inventory changes.
- [ ] `GET /orders/{orderId}` reports `Created`, `Fulfilled`, or `Rejected`.
- [ ] Repeated submissions and repeated event delivery do not duplicate business effects.
- [ ] Integration tests pass with isolated infrastructure.
- [ ] The local stack runs through Podman or Docker Compose.
- [ ] The companion blog article contains all required implementation sections.
