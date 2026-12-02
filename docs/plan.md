# Order Management System Implementation Plan

## Goal

Build a simple, locally runnable order management demo using .NET 10, DotNetCore.CAP, Azure Service Bus, SQL Server, Entity Framework Core, DbUp, and Docker or Podman.

The implementation will demonstrate reliable event-driven communication with CAP's outbox pattern and will be accompanied by a complete blog article.

## Confirmed Requirements

- Order lifecycle:
  - `Created`
  - `AwaitingStock`
  - `Fulfilled`
  - `Rejected`
- Inventory records reservations instead of tracking stock. If any item quantity exceeds 10, the complete order is rejected without successful reservations.
- Otherwise, random simulated availability either permits reservation or publishes a replenishment request and marks the order `AwaitingStock`. Replenishment only logs the request; waiting orders are not resumed.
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
- SKUs are strings in the format `ITEM-XXXXXX`, where each `X` is an ASCII digit.
- Quantities from 1 through 100 are valid API input; the inventory service applies the separate quantity-above-10 rejection rule.
- SQL Server runs in Docker or Podman.
- Azure Service Bus runs through the Azure Service Bus emulator container for local development.
- DbUp manages the application schema; EF Core handles application data access without EF migrations.
- Order and inventory services use separate SQL Server databases and separate DbUp migration runners.
- APIs are anonymous for the local demo.
- Client-provided idempotency keys are out of scope.
- Application-level Inventory event deduplication is out of scope; repeated delivery may repeat work or cause reservation key conflicts.
- Focused decision and status-transition tests are included; broader automated testing is deferred and dedicated migration tests are not required.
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
  - Focused inventory decision and status-transition tests; broader automated testing scope is deferred

All existing solution projects target .NET 10.

Add only the supporting projects needed by the implementation:

- `src/Orders.Contracts`
  - Versioned event contracts shared by the API and inventory service
- `src/Orders.Migrations`
  - DbUp runner and scripts for the orders database
- `src/Inventory.Migrations`
  - DbUp runner and scripts for the inventory database
- `src/Migrations.Common`
  - Shared DbUp runner implementation
- `deploy/compose.yaml`
  - Local SQL Server and Azure Service Bus emulator infrastructure
- `deploy/servicebus/Config.json`
  - Emulator namespace, Service Bus topics, consumer-group subscriptions, and event-name rules
- `deploy/.env.example` and `deploy/README.md`
  - Local-only environment settings and container instructions
- `docs/blog.md`
  - Companion article describing the implementation

## 1. Establish the Solution and Development Environment

- [x] Add a .NET 10 solution containing `Orders.Api`, `Orders.Inventory.Service`, and `Orders.Tests`.
- [x] Add `Orders.Contracts`, both migration projects, and their required project references.
- [x] Select stable, maintained NuGet versions compatible with .NET 10 and pin patched transitive dependencies.
- [ ] Use .NET configuration providers for environment-specific settings.
- [x] Define local-only service names and ports.
- [x] Add container definitions for SQL Server and the Azure Service Bus emulator.
- [x] Add Docker and Podman Compose instructions; the complete infrastructure stack was run and checked with Podman Compose.
- [ ] Ensure the services can run independently and communicate only through the configured transport.

## 2. Build Database Infrastructure

- [x] Create separate orders and inventory databases, each with its own service schema.
- [x] Use separate `Orders.Migrations` and `Inventory.Migrations` runners with independent journals.
- [x] Provide Compose migration containers that wait for SQL Server's health check, run once, and exit.
- [x] Add a migration journal and document script execution order.
- [x] Align order models and tables with the simplified demo; retain GUID identifiers and `DateTimeOffset` timestamps.
- [x] Replace stock-based inventory models and tables with reservation records.
- [x] Preserve the reservation primary key. Application-level duplicate-event tracking is out of scope and the primary key alone does not ensure idempotent processing.
- [ ] Ensure each DbUp runner completes before its application starts. Compose waits for SQL Server health before running migrations; automatic application startup ordering is planned under T049.
- [x] Align DbUp SQL scripts with EF Core mappings, including timestamp storage and an explicit enum mapping; do not use EF migrations.
- [x] Verify the revised scripts apply and rerun safely against a temporary database.
- [ ] Use a separate EF Core `DbContext` for each service, sharing CAP transactions when publishing messages. Implemented; rollback behavior remains to be verified.
- [x] Remove the existing dedicated migration test; automated testing will be addressed later.

## 3. Configure DotNetCore.CAP

- [x] Use SQL Server as CAP's storage provider.
- [x] Use Azure Service Bus as CAP's message transport.
- [ ] Store CAP outbox records in the SQL Server database.
- [x] Configure CAP's broker connection for local emulator usage.
- [ ] Preconfigure `inventory-work` and `order-status` with consumer-group subscriptions and event-name correlation rules; set CAP `AutoProvision` to `false` because its management client does not target the emulator's non-default management port. The updated topology needs an emulator restart and end-to-end routing verification.
- [x] Define local emulator and SQL Server settings through environment variables; do not add cloud authentication.
- [ ] Keep secrets out of source control and use environment variables or secret managers.
- [x] Define CAP event names matching the contract type names for custom producer routing, and keep the contracts in a versioned namespace. The wire names themselves are not versioned.
- [ ] Configure retry and failure behavior suitable for a demo.
- [ ] Verify that CAP dashboard exposure is disabled or access-controlled outside local development.

## 4. Implement Order Management API

- [ ] Implement vertical slices for create order and get order status. Implemented; final HTTP contract verification remains.
- [ ] Use immutable request and response records.
- [x] Add `CreateOrderValidator` using FluentValidation.
- [ ] Validate the following request rules. Implemented; final HTTP boundary verification remains:
  - Customer ID is present
  - At least one order line exists
  - No more than 50 order lines exist
  - SKU matches `ITEM-XXXXXX` with six ASCII digits
  - Quantity is between 1 and 100
  - No SKU appears more than once
- [x] Return `201 Created` with `Location: /orders/{orderId}` for a new order.
- [ ] Publish `OrderSubmitted` through the CAP outbox in the same database transaction as order creation.
- [ ] Return `200 OK` for existing order lookups. Implemented and previously exercised; final verification remains.
- [ ] Return `404 Not Found` for unknown order IDs. Implemented and previously exercised; final verification remains.
- [ ] Use typed results and ProblemDetails for application-controlled errors.
- [ ] Keep the endpoints anonymous.
- [ ] Add OpenAPI metadata for request, response, headers, and status codes.

## 5. Implement Inventory Processing

- [x] Implement a CAP consumer for `OrderSubmitted`.
- Application-level processed-event tracking was removed from the demo; replay may repeat work or cause reservation key conflicts.
- [ ] Validate that the event's order ID and lines are well formed.
- [x] Reject the entire order if any item quantity exceeds 10; do not create successful reservations for other items.
- [ ] Record reservations for all items when simulated stock is available in a transaction.
- [ ] Publish and consume a simulated internal replenishment request and publish `OrderAwaitingStock` when stock is unavailable. Implemented; end-to-end verification remains.
- [ ] Publish `OrderFulfilled` after reservations succeed.
- [ ] Publish `OrderRejected` with a reason when the demo rule rejects the order.
- [ ] Document and verify duplicate-delivery limitations, including repeated messages, reservation key conflicts, and status changes.
- [ ] Define the outbox publication boundary for inventory and status events.

## 6. Implement Status Synchronization

- [ ] Subscribe to `OrderAwaitingStock`, `OrderFulfilled`, and `OrderRejected` in the Order Management API.
- [ ] Update the order status atomically.
- [ ] Apply `AwaitingStock` only from `Created`, and terminal outcomes from `Created` or `AwaitingStock`; terminal statuses are never overwritten.
- [ ] Maintain timestamps for creation and final status.
- [ ] Keep `Created` as the initial status before fulfillment or rejection is known.

## 7. Verification and Testing

Focused tests cover the inventory decision and status transitions; broader automated testing is deferred and dedicated DbUp migration tests are not required.
Verify the local demo manually, including simulated replenishment, successful reservations, whole-order rejection,
status updates, and the limitations of repeated event delivery.

## 8. Local Operations

- [ ] Provide one command for migrations and database startup.
- [ ] Containerize both application services and provide Compose commands or configuration for the complete local stack, with migrations completing before applications start.
- [ ] Document emulator configuration and required local ports.
- [ ] Document SQL Server credentials using development-only values.
- [ ] Document container startup, logs, and shutdown.
- [ ] Verify the complete local workflow through Podman or Docker Compose.

## 9. Blog Article

Maintain the draft in `docs/blog.md` as implementation progresses, replacing planned descriptions with verified code and runnable examples before publication. Use Mermaid Markdown for diagrams:

- [ ] Introduction to the order and inventory scenario.
- [ ] Architecture and component overview.
- [ ] DotNetCore.CAP and outbox pattern explanation.
- [ ] SQL Server schema and isolation design.
- [ ] DbUp migration script walkthrough and EF Core mappings.
- [ ] Azure Service Bus emulator local setup.
- [ ] Order API implementation and HTTP contracts.
- [ ] Inventory reservation processing and whole-order rejection.
- [ ] Consumer idempotency and duplicate delivery handling.
- [ ] Docker and Podman local execution guide.
- [ ] Manual walkthrough of successful and rejected orders.
- [ ] Failure modes, retries, and trade-offs.
- [ ] Limitations of the demo and future enhancements.

## 10. Acceptance Criteria

- [ ] The solution builds on .NET 10.
- [ ] SQL Server and the Azure Service Bus emulator run through containers.
- [ ] Both applications start independently.
- [ ] DbUp creates the required schemas and tables repeatably.
- [ ] `POST /orders` creates an order and publishes `OrderSubmitted` reliably.
- [ ] An order with every quantity at most 10 is fulfilled when simulated stock is available, with reservations recorded atomically.
- [ ] An order with simulated insufficient stock is marked `AwaitingStock`, and the internal subscriber logs the replenishment request without placing a real stock order.
- [ ] An order with any quantity above 10 is rejected without successful reservations for its other items.
- [ ] `GET /orders/{orderId}` reports `Created`, `AwaitingStock`, `Fulfilled`, or `Rejected`.
- [ ] Document that Inventory redelivery can repeat business effects; client submission and Inventory event idempotency are out of scope.
- [ ] The local demo scenarios are verified manually; broader automated testing will be decided later.
- [ ] The local stack runs through Podman or Docker Compose.
- [ ] The companion blog article contains all required implementation sections.
