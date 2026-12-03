# Your Order Was Saved. Did Inventory Hear About It?

*A small .NET demo of transactional messaging with DotNetCore.CAP, SQL Server, and Azure Service Bus.*

> **Work in progress:** The basic flow was exercised before the databases were separated. End-to-end behavior with separate databases, rollback, and concurrency still need verification.

Imagine an API saves an order successfully, then crashes before publishing the message that tells inventory to process it. The customer has an order. Inventory has no idea.

That gap between a database write and a message publish is the problem this demo explores. We’ll follow an order through two .NET services, see where CAP’s outbox fits, and run the supporting infrastructure locally.

This is a focused learning project, not a production-ready commerce platform. The aim is to make the moving parts visible and understandable.

## The demo in one minute

- The **Orders API** accepts orders and reports their status.
- The **Inventory service** rejects an order if any line exceeds 10. Otherwise it randomly simulates stock availability and either reserves the order or requests simulated replenishment.
- **DotNetCore.CAP** persists outgoing messages with application data and delivers them through the broker.
- **SQL Server** stores each service’s data in a separate database.
- **DbUp** applies each service’s SQL scripts; EF Core handles application data access.
- The **Azure Service Bus emulator** provides a local message broker.

Orders accept quantities from 1 to 100. So quantity 11 is a valid request, but inventory rejects it asynchronously. An order starts as `Created` and later becomes `Fulfilled`, `Rejected`, or `AwaitingStock`. The simulated replenishment only logs a request, so waiting orders stay in that state.

```mermaid
flowchart LR
    Client -->|POST /orders| API[Orders API]
    API -->|OrderSubmitted| Work[inventory-work topic]
    Work --> Inventory[Inventory order handler]
    Inventory -->|StockReplenishmentRequested| Work
    Work --> Replenishment[Replenishment handler]
    Inventory -->|OrderAwaitingStock / OrderFulfilled / OrderRejected| Status[order-status topic]
    Status --> API
    Client -->|GET /orders/id| API
    API --> OrdersDB[(Orders database)]
    Inventory --> InventoryDB[(Inventory database)]
```

The client may see `Created` immediately after submitting an order. Inventory processing and subsequent status updates happen later.

## The important problem: two writes, one outcome

Publishing a message directly after saving an order looks straightforward:

1. Save the order to SQL Server.
2. Publish `OrderSubmitted` to the broker.

But these are separate systems. If the order save succeeds and the process fails before step 2, the order is stranded. Reversing the order of operations creates the opposite risk: inventory hears about an order that the database never saved.

CAP’s outbox pattern helps by storing the outgoing message in SQL Server as part of the application transaction. CAP can then deliver the committed message to the broker and retry delivery when needed.

```mermaid
sequenceDiagram
    participant API as Orders API
    participant DB as Orders database
    participant CAP
    participant Bus as Service Bus
    API->>DB: Begin CAP-enabled transaction
    API->>DB: Save order and lines
    API->>CAP: Publish OrderSubmitted
    CAP->>DB: Store outgoing message
    API->>DB: Commit
    CAP->>Bus: Deliver committed message
```

The key is the shared transaction between the order write and CAP’s outbox record. The broker delivery occurs after commit; the API does not try to make a SQL write and a network publish into one distributed transaction.

The outbox does not mean “exactly once.” A message can be delivered more than once, so consumers still need to handle duplicates safely.

## One SQL Server, two service databases

The services run on the same local SQL Server instance, but own separate databases:

| Database | Application schema | CAP storage schema | Owned by |
|---|---|---|---|
| `Orders` | `orders` | `cap_orders` | Orders API |
| `Inventory` | `inventory` | `cap_inventory` | Inventory service |

Each service has its own EF Core `DbContext`. Its CAP storage is configured to use that service’s database as well, so the service’s application data and CAP records share the relevant local transaction boundary.

This is service-level database separation on one SQL Server instance. It helps keep ownership clear, but it is not the same as separate database servers or a production security boundary.

CAP creates its own `Published` and `Received` storage tables under the configured CAP schema when the service starts. DbUp does not create those tables: it creates the application schemas and tables. The SQL login must have permission to create the database and objects used by that service.

## What happens to a submitted order?

The Orders API validates the request, saves the order, then publishes `OrderSubmitted` through CAP in the same CAP-enabled transaction.

The Inventory service uses FluentValidation to validate the event again at its boundary, before opening a transaction, then makes an all-or-nothing decision:

- If any quantity exceeds 10, publish `OrderRejected`; create no reservations.
- Otherwise, randomly simulate availability. If available, record all reservations and publish `OrderFulfilled`.
- If unavailable, publish an internal `StockReplenishmentRequested` and an `OrderAwaitingStock` integration event. No reservations are created.

One CAP subscriber makes the decision and uses a scoped factory to resolve the outcome handler through enum-keyed dependency injection. These handlers are ordinary scoped services, not competing CAP subscribers. They publish within the subscriber's transaction, and the fulfillment handler uses the same scoped database context.

Reservation writes, when present, and outgoing messages are handled together in a CAP-enabled transaction. This demo does not perform application-level deduplication of submitted events. A redelivery can make a different random decision, publish additional events, or hit the reservation primary key if reservations already exist. CAP's outbox and received-message storage do not guarantee exactly-once business effects.

The internal replenishment handler logs the requested items; it does not place an order or resume the waiting order. Delivery can be repeated, so duplicate log entries are possible. The Orders API has a separate subscriber for each status event. Each subscriber applies its update only when the transition is allowed: waiting from `Created`, and terminal outcomes from `Created` or `AwaitingStock`. A late waiting event cannot replace a terminal status.

```mermaid
sequenceDiagram
    participant Client
    participant API as Orders API
    participant ODB as Orders DB
    participant Work as inventory-work topic
    participant Inventory
    participant IDB as Inventory DB
    participant Stock as Replenishment handler
    participant Status as order-status topic

    Client->>API: POST /orders
    API->>ODB: Save Created order and outbox event
    API->>ODB: Commit transaction
    API-->>Client: 201 Created
    ODB-->>Work: CAP delivers OrderSubmitted after commit
    Work->>Inventory: OrderSubmitted
    Inventory->>IDB: Begin transaction
    alt Any item quantity > 10
        Inventory->>IDB: Store OrderRejected in outbox
    else Stock simulated as available
        Inventory->>IDB: Save reservations and OrderFulfilled in outbox
    else Stock simulated as unavailable
        Inventory->>IDB: Store replenishment request and OrderAwaitingStock in outbox
    end
    Inventory->>IDB: Commit transaction
    opt Stock simulated as unavailable
        IDB-->>Work: CAP delivers StockReplenishmentRequested
        Work->>Stock: StockReplenishmentRequested
        Stock->>Stock: Log simulated stock order
    end
    IDB-->>Status: CAP delivers outcome after commit
    Status->>API: Inventory outcome
    API->>ODB: Update if transition is allowed
    Client->>API: GET /orders/{orderId}
    API-->>Client: Current order status
```

### A closer look at the API transaction

The create and lookup routes are separate Minimal API features. The create validator requires a customer ID, 1–50 distinct lines, SKUs in the format `ITEM-` followed by six ASCII digits, and quantities from 1 to 100. Invalid input returns a validation problem; lookup returns `404` for an unknown order.

The essential part of the create handler is:

```csharp
await using var transaction = await db.Database.BeginTransactionAsync(
    publisher, cancellationToken: cancellationToken);
db.Orders.Add(order);
await db.SaveChangesAsync(cancellationToken);
var message = new OrderSubmitted(Guid.NewGuid(), order.Id,
    order.Lines.Select(x => new OrderItem(x.Sku, x.Quantity)).ToArray());
await publisher.PublishAsync(OrderEventNames.Submitted, message, cancellationToken: cancellationToken);
await transaction.CommitAsync(cancellationToken);
```

The SQL Server EF Core provider generates the order's sequential GUID on the client. The event is constructed after saving, and its own event ID is distinct from the order ID. The explicit commit makes the order and CAP's outgoing message durable together. The endpoint returns `201 Created` with a location for the order; that response is not a guarantee that inventory has finished.

The shared contracts live in a `V1` namespace. Their CAP event names are `OrderSubmitted`, `OrderAwaitingStock`, `OrderFulfilled`, and `OrderRejected`: each name matches its .NET contract type, as required by CAP's custom producer mapping. The names themselves do not include a version, and renaming a type changes its wire name. The `.v1` suffix on the consumer-group subscription names is separate from contract versioning.

### Two topics and an internal consumer

The Orders API publishes `OrderSubmitted` to `inventory-work`. Inventory consumes it there and publishes `OrderAwaitingStock`, `OrderFulfilled`, or `OrderRejected` to `order-status`, where the API consumes the outcome. On a shortage, the Inventory host also publishes `StockReplenishmentRequested` to `inventory-work` for its separate `stock-ordering` group.

Each service sets CAP's `TopicPath` to its **incoming** topic. A custom producer selects a different **outgoing** topic:

```csharp
// Orders API: listen for inventory outcomes and publish submissions.
bus.TopicPath = "order-status";
bus.ConfigureCustomProducer<OrderSubmitted>(producer => producer.UseTopic("inventory-work"));

// Inventory service: listen for submissions and publish outcomes.
bus.TopicPath = "inventory-work";
bus.ConfigureCustomProducer<OrderFulfilled>(producer => producer.UseTopic("order-status"));
bus.ConfigureCustomProducer<OrderRejected>(producer => producer.UseTopic("order-status"));
bus.ConfigureCustomProducer<OrderAwaitingStock>(producer => producer.UseTopic("order-status"));
```

These are snippets from the two services' separate CAP configurations, not one shared configuration. CAP still stores the outgoing message in its outbox and delivers it after commit. If a published event name has no matching custom producer, CAP falls back to the service's `TopicPath`. The internal replenishment event uses that default; an event sent to a different topic needs an explicit producer configuration.

The emulator pre-creates subscriptions and correlation rules. CAP sets the Service Bus message Subject to the event name; each rule matches that Subject:

| Topic | Subscription | Matching events |
|---|---|---|
| `inventory-work` | `orders-inventory-service.v1` | `OrderSubmitted` |
| `inventory-work` | `stock-ordering.v1` | `StockReplenishmentRequested` |
| `order-status` | `orders-api.v1` | `OrderAwaitingStock`, `OrderFulfilled`, `OrderRejected` |

The broker rule selects the subscription; CAP then selects the handler. With `AutoProvision = false`, CAP does not create or update these rules. See the [local infrastructure guide](../deploy/README.md) for setup and migration considerations.

## Keeping schema changes separate from application code

EF Core is used for application reads and writes, not for schema migrations. DbUp runs ordered SQL scripts from separate console projects:

- `Orders.Migrations` creates the `orders` schema and order tables in `Orders`.
- `Inventory.Migrations` creates the `inventory` schema and reservations in `Inventory`.

Each database has its own `dbo.SchemaVersions` journal. DbUp records the scripts it has applied and skips them on a rerun. Each script runs in its own transaction.

The console entry points load their connection settings from environment configuration and pass the values to `Migrations.Common`, which contains the shared DbUp runner. Compose supplies the connection string without a password and a separate `Migrations__SqlPassword`; the runner uses `SqlConnectionStringBuilder` to combine them. The application services do not execute DbUp themselves.

The tables retain primary and foreign keys for identity and relationships. They intentionally omit check and default constraints for this demo; the services supply status and timestamps, while application validation and processing enforce business rules.

**Already have an older schema?** DbUp does not rerun already-journaled scripts or move existing data. The inventory creation script no longer creates the old processed-event table, but it does not remove that table from an existing database. Use fresh databases or plan a data migration explicitly. Do not drop existing databases or tables without reviewing them.

## Run it locally

The Compose file starts SQL Server, the two migration containers, and the Service Bus emulator. It does not containerize the API or Inventory service yet; those run on the host.

1. Copy `deploy\.env.example` to `deploy\.env`.
2. Review and accept the SQL Server and Service Bus emulator license terms, then set `ACCEPT_EULA=Y`.
3. Set a strong, development-only `MSSQL_SA_PASSWORD` in `deploy\.env`. Keep the file untracked.
4. From the repository root, start the infrastructure and migrations:

```powershell
podman compose --env-file deploy\.env -f deploy\compose.yaml up -d
```

Use `docker compose` if that is your local container engine. SQL Server’s health check gates both migration services; they each apply their scripts and exit. The emulator starts separately and checks its SQL dependency. Because this command is detached, inspect both migration containers before starting the applications:

```powershell
podman compose --env-file deploy\.env -f deploy\compose.yaml ps -a
podman compose --env-file deploy\.env -f deploy\compose.yaml logs orders-migrations inventory-migrations
```

Both migration containers should exit with code `0`. Check emulator readiness at `http://localhost:5300/health`. See the [local infrastructure guide](../deploy/README.md) for ports and further setup details.

For the emulator setup, Compose pre-creates both topics, their subscriptions, and matching correlation rules. CAP consumer groups use the default `v1` suffix, so the subscription names end in `.v1`. The services use matching group names and `AutoProvision = false`; see the infrastructure guide for why this is needed with the emulator.

### Configure and start the host services

After migrations complete, configure and start the Orders API in one PowerShell session. Use the same SQL password as `MSSQL_SA_PASSWORD` in `deploy\.env`:

```powershell
$env:ConnectionStrings__OrdersDb = 'Server=127.0.0.1,1433;Database=Orders;User Id=sa;Password=<local-password>;Encrypt=True;TrustServerCertificate=True'
$env:ConnectionStrings__AzureServiceBus = 'Endpoint=sb://localhost;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=SAS_KEY_VALUE;UseDevelopmentEmulator=true;'
dotnet run --project src\Orders.Api\Orders.Api.csproj --no-launch-profile --urls http://127.0.0.1:5187
```

For the Inventory service, set local development user secrets once. Use the same SQL password and port as above:

```powershell
dotnet user-secrets set --project src\Orders.Inventory.Service\Orders.Inventory.Service.csproj "ConnectionStrings:InventoryDb" "Server=127.0.0.1,1433;Database=Inventory;User Id=sa;Password=<local-password>;Encrypt=True;TrustServerCertificate=True"
dotnet user-secrets set --project src\Orders.Inventory.Service\Orders.Inventory.Service.csproj "ConnectionStrings:AzureServiceBus" "Endpoint=sb://localhost;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=SAS_KEY_VALUE;UseDevelopmentEmulator=true;"
```

In another PowerShell session, start the inventory consumer in Development:

```powershell
$env:DOTNET_ENVIRONMENT = 'Development'
dotnet run --project src\Orders.Inventory.Service\Orders.Inventory.Service.csproj
```

User Secrets are stored outside the project but are not encrypted; use them only for local development and do not commit credentials. The current Inventory host explicitly adds its user-secrets provider after environment variables, so a secret for the same key takes precedence. It also explicitly loads user secrets outside Development; this is a demo configuration, not a production secrets strategy.

### Place an order

With both host services running, submit a small valid order:

```powershell
$body = @{
    customerId = 'customer-1'
    lines = @(@{ sku = 'ITEM-000001'; quantity = 2 })
} | ConvertTo-Json -Depth 4

$order = Invoke-RestMethod -Method Post `
    -Uri 'http://127.0.0.1:5187/orders' `
    -ContentType 'application/json' `
    -Body $body

Invoke-RestMethod -Uri "http://127.0.0.1:5187/orders/$($order.id)"
```

The order may initially be `Created`; repeat the lookup after inventory processes it. A quantity of `2` can lead to `Fulfilled` or `AwaitingStock` because availability is random. For a waiting order, inspect the Inventory logs for the simulated replenishment request. Submit a new order with quantity `11` to see the asynchronous rejection and its reason. The demo has no client submission idempotency key, so repeating the POST creates another order. It also does not deduplicate redelivery of the same submitted event.

## What this demo deliberately leaves out

This is a local learning project, not a production design. Availability is random and does not model real stock or concurrent allocation. Replenishment only writes a log and does not resume waiting orders. The API is anonymous, client-request and Inventory consumer idempotency are out of scope, and the Azure Service Bus emulator is for development and testing rather than durable production messaging. Automated tests are outside this demo's scope; separate-database end-to-end verification, rollback, failure-path, and concurrency checks remain.

Those limitations are useful discussion points, too. A production system would need to revisit authentication, real inventory concurrency, deployment, observability, retry and dead-letter policy, and automated testing.

## Further reading

- [DotNetCore.CAP documentation](https://cap.dotnetcore.xyz/)
- [Azure Service Bus emulator overview](https://learn.microsoft.com/azure/service-bus-messaging/overview-emulator)
- [DbUp documentation](https://dbup.readthedocs.io/)
- [EF Core documentation](https://learn.microsoft.com/ef/core/)
