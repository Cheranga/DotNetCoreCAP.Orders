# Order Management System Requirements

Plan is to use `DotNetCore CAP` to integrate an order management api with an inventory processing service.
The order management api will be responsible for receiving orders and sending them to the inventory processing service
for fulfillment.
The inventory processing service will handle the actual processing of the orders, including checking
inventory levels, updating stock, and notifying the order management api of the order status.

## Context

Context is to create a BLOG post to document the implementation of the order management system using DotNetCore CAP,
Azure Service Bus, SQL Server, and DbUp in a production-like environment.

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

### SQL Server

To store the order and inventory data, we will use SQL Server as the database management system.

* For this demo, we will store the order and inventory data in a single database, but using separate schemas for each
  service to ensure data isolation and maintainability.
* SQL server will also be used as the storage provider for CAP, allowing us to persist messages in the same database as
  the application data.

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
* Orders begin in `Created` and end in `Fulfilled` or `Rejected`.
* If any SKU is missing or has insufficient stock, reject the complete order without changing any inventory.
* The API provides `POST /orders` and `GET /orders/{orderId}` and is anonymous for this local demo.
* Order creation requires a client-provided idempotency key. Reusing the key with the same request returns the original order; reusing it with a different request returns `409 Conflict`.
* Duplicate delivery of CAP events must not repeat business effects.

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
