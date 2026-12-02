# Your Order Was Saved. Did Inventory Hear About It?

*A small .NET demo of transactional messaging with DotNetCore.CAP, SQL Server, and Azure Service Bus.*

Imagine an API saves an order successfully, then crashes before publishing the message that tells inventory to process it. The customer has an order. Inventory has no idea.

That gap between a database write and a message publish is the problem this demo explores. We’ll follow an order through two .NET services, see where CAP’s outbox fits, and run the supporting infrastructure locally.

This is a focused learning project, not a production-ready commerce platform. The aim is to make the moving parts visible and understandable.

## The demo in one minute

- The **Orders API** accepts orders and reports their status.
- The **Inventory service** reserves an order if every line has a quantity of 10 or less. If any line exceeds 10, it rejects the entire order.
- **DotNetCore.CAP** persists outgoing messages with application data and delivers them through the broker.
- **SQL Server** stores each service’s data in a separate database.
- **DbUp** applies each service’s SQL scripts; EF Core handles application data access.
- The **Azure Service Bus emulator** provides a local message broker.

Orders accept quantities from 1 to 100. So quantity 11 is a valid request, but inventory rejects it asynchronously. An order starts as `Created` and later becomes `Fulfilled` or `Rejected`.

```mermaid
flowchart LR
    Client -->|POST /orders| API[Orders API]
    API -->|OrderSubmitted| Bus[CAP + Azure Service Bus]
    Bus --> Inventory[Inventory service]
    Inventory -->|OrderFulfilled / OrderRejected| Bus
    Bus --> API
    Client -->|GET /orders/id| API
    API --> OrdersDB[(Orders database)]
    Inventory --> InventoryDB[(Inventory database)]
```

The client may see `Created` immediately after submitting an order. Inventory processing and the final status update happen later.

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

The Inventory service validates the event again at its boundary. It records the event ID in its processed-event table, then applies the all-or-nothing quantity rule:

- If any quantity exceeds 10, publish `OrderRejected`; create no reservations.
- Otherwise, record all reservations and publish `OrderFulfilled`.

The processed-event record, reservation writes, and outgoing outcome are handled together in a CAP-enabled transaction. A repeated event ID is recognized, preventing a second set of reservations or another outcome from being produced. One fulfilled-event replay was exercised locally; rejected-event replay, concurrency, and further failure cases remain to be verified.

Finally, the Orders API handles the outcome. It updates an order only when the current status is `Created`, so a later result cannot replace a terminal status.

```mermaid
sequenceDiagram
    participant Client
    participant API as Orders API
    participant ODB as Orders DB
    participant Bus as CAP / Service Bus
    participant Inventory
    participant IDB as Inventory DB

    Client->>API: POST /orders
    API->>ODB: Save Created order + outbox event
    API-->>Client: 201 Created
    Bus->>Inventory: OrderSubmitted
    Inventory->>IDB: Record event ID
    alt Any item quantity > 10
        Inventory->>IDB: Commit processed event (no reservations)
        Inventory->>Bus: OrderRejected + reason
    else Every quantity <= 10
        Inventory->>IDB: Save all reservations + processed event
        Inventory->>Bus: OrderFulfilled
    end
    Bus->>API: Inventory outcome
    API->>ODB: Update only if status is Created
    Client->>API: GET /orders/{orderId}
    API-->>Client: Current order status
```

## Keeping schema changes separate from application code

EF Core is used for application reads and writes, not for schema migrations. DbUp runs ordered SQL scripts from separate console projects:

- `Orders.Migrations` creates the `orders` schema and order tables in `Orders`.
- `Inventory.Migrations` creates the `inventory` schema, reservations, and processed-event table in `Inventory`.

Each database has its own `dbo.SchemaVersions` journal. DbUp records the scripts it has applied and skips them on a rerun. Each script runs in its own transaction.

The tables retain primary and foreign keys for identity and relationships. They intentionally omit check and default constraints for this demo; the services supply status and timestamps, while application validation and processing enforce business rules.

**Already have the old shared-database schema?** The new scripts do not move or delete existing data, and DbUp does not rerun already-journaled scripts. Use fresh `Orders` and `Inventory` databases for this setup, or plan a data migration explicitly before switching connections. Do not drop existing databases or tables without reviewing them.

## Run it locally

The Compose file starts SQL Server, the two migration containers, and the Service Bus emulator. It does not containerize the API or Inventory service yet; those run on the host.

1. Copy `deploy\.env.example` to `deploy\.env`.
2. Review and accept the SQL Server and Service Bus emulator license terms, then set `ACCEPT_EULA=Y`.
3. Set a strong, development-only `MSSQL_SA_PASSWORD` in `deploy\.env`. Keep the file untracked.
4. From the repository root, start the infrastructure and migrations:

```powershell
podman compose --env-file deploy\.env -f deploy\compose.yaml up -d
```

Use `docker compose` if that is your local container engine. SQL Server’s health check gates both migration services; they each apply their scripts and exit. The emulator starts separately and checks its SQL dependency. Because this command is detached, check that both migration containers exited successfully before starting the applications. See the [local infrastructure guide](../deploy/README.md) for logs, ports, and troubleshooting.

For the emulator setup, Compose pre-creates the CAP topic and subscriptions. CAP consumer groups use the default `v1` suffix, so the subscription names end in `.v1`. The services use matching group names and `AutoProvision = false`; see the infrastructure guide for why this is needed with the emulator.

### Configure and start the host services

After migrations complete, configure and start the Orders API in one PowerShell session. Use the same SQL password as `MSSQL_SA_PASSWORD` in `deploy\.env`:

```powershell
$env:ConnectionStrings__OrdersDb = 'Server=127.0.0.1,1433;Database=Orders;User Id=sa;Password=<local-password>;Encrypt=True;TrustServerCertificate=True'
$env:ConnectionStrings__AzureServiceBus = 'Endpoint=sb://localhost;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=SAS_KEY_VALUE;UseDevelopmentEmulator=true;'
dotnet run --project src\Orders.Api\Orders.Api.csproj --no-launch-profile --urls http://127.0.0.1:5187
```

For the Inventory service, set local development user secrets once:

```powershell
dotnet user-secrets set --project src\Orders.Inventory.Service\Orders.Inventory.Service.csproj "ConnectionStrings:InventoryDb" "Server=127.0.0.1,1433;Database=Inventory;User Id=sa;Password=<local-password>;Encrypt=True;TrustServerCertificate=True"
dotnet user-secrets set --project src\Orders.Inventory.Service\Orders.Inventory.Service.csproj "ConnectionStrings:AzureServiceBus" "Endpoint=sb://localhost;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=SAS_KEY_VALUE;UseDevelopmentEmulator=true;"
```

In another PowerShell session, start the inventory consumer in Development:

```powershell
$env:DOTNET_ENVIRONMENT = 'Development'
dotnet run --project src\Orders.Inventory.Service\Orders.Inventory.Service.csproj
```

User Secrets are for local development and are not encrypted. Environment variables override configuration and can be used instead. Do not commit credentials.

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

The order may initially be `Created`; repeat the lookup after inventory processes it. Submit a new order with quantity `11` to see the asynchronous rejection and its reason. The demo has no client submission idempotency key, so repeating the POST creates another order.

## What this demo deliberately leaves out

This is a local learning project, not a production design. The quantity rule does not model real stock or concurrent allocation. The API is anonymous, client-request idempotency is out of scope, and the Azure Service Bus emulator is for development and testing rather than durable production messaging. Automated tests have been deferred; failure-path and concurrency verification remain.

Those limitations are useful discussion points, too. A production system would need to revisit authentication, real inventory concurrency, deployment, observability, retry and dead-letter policy, and automated testing.

## Further reading

- [DotNetCore.CAP documentation](https://cap.dotnetcore.xyz/)
- [Azure Service Bus emulator overview](https://learn.microsoft.com/azure/service-bus-messaging/overview-emulator)
- [DbUp documentation](https://dbup.readthedocs.io/)
- [EF Core documentation](https://learn.microsoft.com/ef/core/)
