# Building an Event-Driven Order Demo with .NET and CAP

> **Draft:** This article is being written alongside the implementation. The local infrastructure is available, but the order and inventory services described below are still being built. Implementation details and walkthroughs will be added as they are verified.

An order API needs to save an order and tell an inventory service about it. That sounds like two simple operations, until the database write succeeds and the message fails to publish. The order exists, but inventory never hears about it.

In this article, we will build a small local demo that explores that problem with [DotNetCore.CAP](https://cap.dotnetcore.xyz/), SQL Server, and the Azure Service Bus emulator. We will use Entity Framework Core for data access and DbUp to manage the database schema.

The goal is not to build a complete commerce platform. It is to make the event flow, the outbox pattern, and a few practical reliability considerations easy to see.

## The scenario

Our demo has two services:

- **Orders API** accepts an order and exposes its current status.
- **Inventory service** receives the order, decides whether it can be reserved, and sends the result back.

To keep inventory logic deliberately simple, we will use a demo rule instead of tracking real stock: if any item has a quantity greater than 10, the entire order is rejected. Otherwise, the service records reservations for all its items.

The API will accept quantities from 1 to 100. That distinction is intentional: an order with quantity 11 is a valid request, but the inventory service will reject it asynchronously. The order starts as `Created` and eventually becomes `Fulfilled` or `Rejected`.

The planned flow is:

```mermaid
sequenceDiagram
    participant Client
    participant Orders as Orders API
    participant Inventory as Inventory service
    Client->>Orders: POST /orders
    Orders-->>Client: Order created
    Orders--)Inventory: OrderSubmitted
    Note over Inventory: Record reservations or reject
    Inventory--)Orders: OrderFulfilled or OrderRejected
    Client->>Orders: GET /orders/{orderId}
    Orders-->>Client: Current status
```

The API response and the inventory outcome are separate events in time. A client may initially see `Created` before the result arrives.

## Why use an outbox?

Saving an order and sending a message directly to a broker are two separate operations. If the application crashes between them, the database and broker can disagree.

The outbox pattern addresses this by recording the outgoing message in the same database transaction as the application data. After that transaction commits, CAP can deliver the recorded message to the broker and retry delivery when necessary. In this demo, the intended transaction boundary is the EF Core order write together with CAP's outbox write in SQL Server.

An outbox does **not** make a handler run exactly once. A message may be delivered more than once, so the inventory handler must be idempotent: processing a duplicate must not create duplicate reservations or repeat business effects. We will make that behavior explicit in the implementation.

## The local stack

| Component | Role |
| --- | --- |
| .NET 10 | Hosts the order API and inventory service |
| EF Core | Reads and writes application data |
| DbUp | Applies ordered SQL schema scripts; EF migrations are not used |
| SQL Server | Stores application data and CAP's outbox records |
| CAP | Persists and publishes events and invokes subscribers |
| Azure Service Bus emulator | Provides a local message broker |
| Podman or Docker | Runs SQL Server and the emulator in containers |

Both services will use the same SQL Server database for this local demo, with separate `orders` and `inventory` schemas and separate EF Core contexts. Schema separation helps organize ownership, but it is not the same as separate databases or a security boundary by itself.

## Starting the infrastructure

The repository includes a Compose configuration for SQL Server and the Service Bus emulator. From the repository root:

1. Copy `deploy\.env.example` to `deploy\.env`.
2. Review and accept the SQL Server and Service Bus emulator license terms, then set `ACCEPT_EULA=Y`.
3. Set a strong, development-only `MSSQL_SA_PASSWORD` in `deploy\.env`. Keep this file out of source control.
4. Start the containers:

```powershell
podman compose --env-file deploy\.env -f deploy\compose.yaml up -d
```

Use `docker compose` instead if you have Docker. The configuration starts SQL Server before the emulator, but it does not wait for SQL Server readiness. The [local infrastructure guide](../deploy/README.md) includes ports, connection settings, and emulator readiness details. Podman has been used for the infrastructure in this project; Microsoft documents Docker as the emulator prerequisite.

The emulator uses SQL Server as an internal dependency, so you may notice emulator-created databases alongside the application database. Those are not the order and inventory tables.

### A note on CAP subscriptions

For this emulator setup, the Compose configuration pre-creates the CAP topic and subscriptions. CAP consumer groups use the default `v1` version suffix, so the configured subscription names include `.v1`. The planned CAP configuration will use matching group names and disable auto-provisioning for the emulator. See the [infrastructure guide](../deploy/README.md#cap-and-emulator-compatibility) for the details.

## EF Core and DbUp

EF Core will map the application models and handle database access. DbUp will run the SQL scripts that create and change the schema. Keeping these responsibilities separate lets the article show the SQL explicitly while still using EF Core in the services.

The DbUp runner applies three embedded scripts in order: one creates the service schemas, one creates the order tables, and one creates the reservation tables. It records completed scripts in `dbo.SchemaVersions` and runs each script in its own transaction. No stock seed data is needed.

The order and reservation tables use `datetimeoffset` for timestamps. Reservations use an order ID and SKU as a composite key; each service also has a processed-event table. These tables provide places to record duplicate handling, but they do not implement it on their own. The inventory consumer must record processing and its outcome atomically, including for rejected orders that produce no reservations. EF Core mappings and consumers are still to be implemented.

DbUp skips scripts already recorded in its journal. The initial scripts were revised during development, so a database created using the earlier stock-based scripts needs an explicit upgrade or a new database; rerunning the revised scripts will not change it. See the [migration guide](../deploy/README.md#database-migrations).

## From order to reservation

The next sections will follow the actual code as it is implemented:

1. Create an order and write its `OrderSubmitted` event through the CAP outbox in the same transaction.
2. Consume the event in the inventory service, reject the whole order when an item exceeds 10, or record all reservations together.
3. Publish the outcome and update the order status.
4. Handle duplicate deliveries without repeating business effects.

We will include runnable requests and the relevant code once the endpoints and consumers are available.

## Boundaries of the demo

This is a local learning exercise, not a production deployment. The quantity rule is artificial; it does not model real stock or concurrent inventory allocation. The API is anonymous, client-request idempotency is out of scope, and automated testing will be discussed later. The Service Bus emulator is intended for development and testing, and its messages and entities do not persist across container restarts.

These choices keep the example focused on CAP and the flow between services. A production system would need to revisit authentication, request deduplication, real inventory concurrency, monitoring, deployment, and testing.

## Further reading

- [DotNetCore.CAP documentation](https://cap.dotnetcore.xyz/)
- [Azure Service Bus emulator overview](https://learn.microsoft.com/azure/service-bus-messaging/overview-emulator)
- [DbUp documentation](https://dbup.readthedocs.io/)
- [EF Core documentation](https://learn.microsoft.com/ef/core/)
