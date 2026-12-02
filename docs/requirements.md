# Order Management System Requirements

Plan is to use `DotNetCore CAP` to integrate an order management api with an inventory processing service.
The order management api will be responsible for receiving orders and sending them to the inventory processing service
for fulfillment.
The inventory processing service will evaluate orders, record reservations for accepted orders,
and notify the order management api of the outcome.

## Context

Context is to create a BLOG post documenting a simple order management demo using DotNetCore CAP,
Azure Service Bus, SQL Server, Entity Framework Core, and DbUp.

The implementation is a local-only demo. Azure deployment and Managed Identity configuration are out of scope.

## Technology stack

### DotNetCore CAP

[CAP](https://cap.dotnetcore.xyz/) is a .NET library that supports distributed transactions and event-driven
communication through an EventBus.
It uses the Outbox pattern to persist messages alongside application data and supports pluggable message transports
and
storage providers.

### Azure Service Bus

ASB will be used for message transport between the order management api and the inventory processing service.

* The Orders API publishes `OrderSubmitted` to `inventory-work`; the inventory service subscribes to it.
* Inventory publishes an internal `StockReplenishmentRequested` event to `inventory-work` when simulated stock is unavailable. A separate consumer group logs the simulated request without ordering stock.
* The inventory service publishes `OrderAwaitingStock`, `OrderFulfilled`, and `OrderRejected` to `order-status`; the Orders API subscribes to them.
* Emulator subscriptions use correlation rules matching the CAP event names. Contract types live in the `V1` namespace,
  while the event names match their CLR type names for CAP custom producer routing.

### SQL Server

To store the order and inventory data, we will use SQL Server as the database management system.

* Order and inventory data use separate databases on the same SQL Server, with each service owning its own schema.
* SQL Server is also the CAP storage provider; each service stores its CAP messages in its own application database.
* Use Entity Framework Core for application data access, with one `DbContext` per service and `DateTimeOffset` for timestamp properties.
* Use DbUp SQL scripts for schema changes; do not use EF Core migrations.
* Use separate `Orders.Migrations` and `Inventory.Migrations` runners for the two databases.

### DbUp

DbUp is a .NET library that helps you to deploy changes to SQL Server databases. It tracks which SQL scripts have been
run already, and runs the change scripts that are needed to get your database up to date.

* Order management api
* Inventory processing service

### Podman or Docker

Preference is to use Podman for containerization.

* Both order management api and inventory processing service will be containerized.
* SQL Server and the Azure Service Bus emulator must be runnable in containers.
* Both these components should be able to run in a containerized environment and locally using podman or docker
* Both these components should be able to run independently of each other, but should be able to communicate with each
  other through the message bus.

## Order and API behavior

* An order contains a customer ID and one or more SKU/quantity lines.
* An order may contain at most 50 lines, with a quantity from 1 through 100 per line.
* Repeated SKU lines within one request are rejected as a validation error.
* SKUs are strings in the format `ITEM-XXXXXX`, where each `X` is an ASCII digit.
* Orders begin in `Created` and become `Fulfilled`, `Rejected`, or `AwaitingStock`. Awaiting orders remain in that state in this demo.
* The inventory service records reservations rather than maintaining stock levels.
* To demonstrate asynchronous rejection, reject the entire order if any item quantity exceeds 10. Create no successful reservation records for other items in a rejected order.
* Otherwise randomly simulate stock availability: reserve all lines if available, or request simulated replenishment and mark the order `AwaitingStock` without creating reservations.
* Quantities from 1 through 100 remain valid API input; quantities above 10 are rejected by the inventory service, not by the API.
* The API provides `POST /orders` and `GET /orders/{orderId}` and is anonymous for this local demo.
* The inventory service publishes the outcome and the API updates the order status, including a reason for rejection.
* Client-provided idempotency keys and application-level Inventory event deduplication are out of scope. Duplicate deliveries can repeat work or fail on the reservation primary key.

## Testing

Focused unit tests cover the simulated inventory decision and order-status transitions; broader automated testing is deferred. Dedicated DbUp migration tests are not required.

## Documentation

Plan is to prepare a BLOG post to document the implementation of the order management system using DotNetCore CAP, Azure
Service Bus, SQL Server, and DbUp.
The blog post will cover the following topics:

* Introduction to the order management system and its components
* Overview of the technology stack used in the implementation
* Step-by-step guide to implementing the order management api and inventory processing service using DotNetCore
* Integration with Azure Service Bus for message transport
* Using SQL Server as the database management system and storage provider for CAP
* Using DbUp to deploy changes to the SQL Server database
* Conclusion and future enhancements
