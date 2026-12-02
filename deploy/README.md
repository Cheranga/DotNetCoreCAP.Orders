# Local Infrastructure

This Compose file starts SQL Server and the Azure Service Bus emulator on a shared network. The SQL Server instance is also the emulator's required storage dependency.

## Configuration

1. Copy `.env.example` to `.env`.
2. Review and accept the SQL Server and Service Bus emulator EULAs before setting `ACCEPT_EULA=Y`.
3. Replace `MSSQL_SA_PASSWORD` with a unique, strong password used only for local development.
4. Keep `.env` untracked; only `.env.example` belongs in source control.

Compose exposes these configurable host ports:

| Variable | Default | Service |
| --- | ---: | --- |
| `SQLSERVER_HOST_PORT` | `1433` | SQL Server |
| `SERVICEBUS_AMQP_HOST_PORT` | `5672` | Azure Service Bus AMQP TCP |
| `SERVICEBUS_MANAGEMENT_HOST_PORT` | `5300` | Emulator management and health API |

When running a .NET service directly on the host, configure:

- `ConnectionStrings__OrdersDb` for the API and `ConnectionStrings__InventoryDb` for the inventory service, using the local SQL Server connection string (`Server=127.0.0.1,<SQLSERVER_HOST_PORT>`).
- `ConnectionStrings__AzureServiceBus` for each service, using the local emulator connection string.

When application containers are attached to this Compose network, use `sqlserver` as the SQL Server host and `servicebus-emulator` as the Service Bus endpoint host. The emulator's static key is for local development only.

The database connection strings use SQL authentication with the local SA account. Do not check real passwords into source control.

## CAP and Emulator Compatibility

CAP's Azure Service Bus provider uses `Azure.Messaging.ServiceBus` 7.20.1, the SDK version Microsoft documents as supporting the emulator. The emulator supports AMQP over TCP (not AMQP WebSockets). CAP uses `AutoProvision = false` for this emulator setup: CAP otherwise uses its administration client against the default HTTP management port, whereas the emulator's management API is on port 5300. CAP does not create subscription rules when auto-provisioning is disabled.

`Config.json` pre-creates the topics, subscriptions, and correlation rules. The rules match the Service Bus message Subject, which CAP sets to the event name:

| Topic | Subscription | Event names |
| --- | --- | --- |
| `inventory-work` | `orders-inventory-service.v1` | `OrderSubmitted` |
| `inventory-work` | `stock-ordering.v1` | `StockReplenishmentRequested` |
| `order-status` | `orders-api.v1` | `OrderAwaitingStock`, `OrderFulfilled`, `OrderRejected` |

CAP appends `.v1` to consumer group names; keep the base group names in code aligned with these configured subscriptions. The emulator's `Label` rule field matches the Service Bus Subject. CAP's `TopicPath` specifies the topic each service consumes from; its custom producers route outgoing events to the other topic. The producer's generic type name must exactly match the published CAP event name, so the shared event name constants use `nameof` their contract types. Renaming a contract type therefore changes its wire name and requires a coordinated migration.

CAP falls back to `TopicPath` when an event name has no matching custom producer. Internal `StockReplenishmentRequested` deliberately uses this default; events for another topic need an explicit producer mapping. Add a corresponding subscription rule for each event. Verify the effective broker rules do not include a catch-all `$Default` rule; otherwise nonmatching messages can still reach the subscription.

This replaces the previous `accepted-orders` topic, and earlier versions used a `cap` topic and the `orders.submitted.v1`, `orders.fulfilled.v1`, and `orders.rejected.v1` wire names. For an existing deployment, drain or explicitly migrate pending CAP outbox records and broker messages before switching producers and consumers; the new handlers and rules do not consume the old names. Coordinate external consumers too. The emulator loses its entities and messages on restart, so inspect pending messages before recreating it with the updated configuration. In Azure, either provision matching topics, subscriptions and rules externally with `AutoProvision = false`, or let CAP manage them; CAP may remove rules that do not match its subscriber configuration.

The emulator is a development/test-only service. It does not preserve broker entities or messages when its container restarts, and Microsoft recommends sequential test scenarios. Automated integration testing is deferred.

Microsoft documents Docker as the emulator prerequisite. Podman is OCI-compatible and `podman compose` can run the Compose file, but Microsoft does not list Podman as an officially supported engine. Verify the complete stack on the intended Podman host before relying on it.

## Start and Stop

After creating `deploy/.env` and accepting the EULAs:

```powershell
docker compose --env-file deploy/.env -f deploy/compose.yaml up -d
```

Or with Podman:

```powershell
podman compose --env-file deploy/.env -f deploy/compose.yaml up -d
```

SQL Server's health check runs a query with `sqlcmd`, using `SQLCMDPASSWORD` set to the same value as `MSSQL_SA_PASSWORD`. Compose starts SQL Server before the emulator without waiting for health; the emulator checks its own SQL dependency during startup. Check emulator readiness at `http://localhost:5300/health` before connecting. Stop the local stack with the corresponding `compose ... down` command.

The emulator reads `servicebus/Config.json` at startup. After changing it, restart the emulator using `podman compose --env-file deploy/.env -f deploy/compose.yaml restart servicebus-emulator` from the repository root, or use `docker compose` instead. **Restarting discards emulator messages and entities.** Review any pending messages first. Check the emulator logs for topic, subscription, and filter creation; successful startup alone does not verify end-to-end delivery or the absence of a catch-all rule.

## Database Migrations

The current scripts describe the reservation-based demo. The order and inventory services use separate `Orders` and `Inventory` databases, each with its own EF Core context, application schema, CAP storage schema, and migration journal.

Run each service's migrations **before starting that application**. Compose starts both migration containers during normal startup after SQL Server becomes healthy; each runs once and exits. The applications do not apply migrations on startup. The SQL login requires permission to create both databases, schemas, tables, and indexes.

To run either migration container separately, use the following commands. Compose starts SQL Server if needed and waits for its health check to pass; it supplies the database connection settings and SQL Server password from `deploy/.env`:

```powershell
podman compose --env-file deploy/.env -f deploy/compose.yaml run --build --rm orders-migrations
podman compose --env-file deploy/.env -f deploy/compose.yaml run --build --rm inventory-migrations
```

Use `docker compose` instead if you have Docker. If SQL Server fails its health check or migrations fail, the command exits nonzero. Each runner adds the separately supplied password using `SqlConnectionStringBuilder`, which handles special characters in the password. When using `compose up -d`, check both migration containers' exit statuses and logs before starting the applications; detached startup does not report migration completion.

Alternatively, run each migration application on the host. The entry points use .NET's environment-variable configuration provider and pass the connection string and separate password to the shared runner:

```powershell
# Replace <local-password> and the port with your local values.
$env:Migrations__SqlPassword = '<local-password>'
$env:ConnectionStrings__Orders = 'Server=127.0.0.1,1433;Database=Orders;User Id=sa;Encrypt=True;TrustServerCertificate=True'
dotnet run --project src\Orders.Migrations\Orders.Migrations.csproj
$env:ConnectionStrings__Inventory = 'Server=127.0.0.1,1433;Database=Inventory;User Id=sa;Encrypt=True;TrustServerCertificate=True'
dotnet run --project src\Inventory.Migrations\Inventory.Migrations.csproj
```

Each runner requires a connection string and password and exits nonzero on failure. Do not commit credentials. Configure the API's `ConnectionStrings__OrdersDb` to point to `Orders` and the inventory service's `ConnectionStrings__InventoryDb` to point to `Inventory`.

Each DbUp runner applies its own embedded scripts in numeric order, one transaction per script, and records completed scripts in its database's `dbo.SchemaVersions`:

1. `Orders.Migrations` creates the `orders` schema, orders, order lines, and order-side processed events.
2. `Inventory.Migrations` creates the `inventory` schema and reservations.

No inventory seed data is required: the demo uses a quantity-based rejection rule and random simulated availability rather than stock levels. Simulated replenishment only logs a request; it does not place an order or resume orders waiting for stock.

Rerunning migrations skips journaled scripts and does not reset existing records. For subsequent changes after applying the scripts, add a new numbered script rather than editing an applied script.

Earlier versions placed both services' tables in one database. DbUp does not rerun already journaled scripts or move application data. The inventory creation script has also changed to omit `inventory.ProcessedEvents`; existing databases that already applied it retain that table. Use a fresh inventory database or plan a data migration explicitly. Do not delete existing databases or tables without reviewing their data.

SKUs use the format `ITEM-XXXXXX`, where each `X` is an ASCII digit. Duplicate SKUs in an order are rejected.

The tables retain primary and foreign keys but omit SQL check and default constraints. EF Core generates sequential order GUIDs on the client, and the services supply status and UTC timestamps. Application validation and processing must enforce business rules; the database alone does not enforce them.

The scripts use `datetimeoffset` for timestamps and a string order status. EF Core maps the `OrderStatus` enum to that stored string.

## Run the services on the host

After migrations complete, configure the API in its PowerShell session. Replace the password and port with your local values:

```powershell
$env:ConnectionStrings__OrdersDb = 'Server=127.0.0.1,1433;Database=Orders;User Id=sa;Password=<local-password>;Encrypt=True;TrustServerCertificate=True'
$env:ConnectionStrings__AzureServiceBus = 'Endpoint=sb://localhost;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=SAS_KEY_VALUE;UseDevelopmentEmulator=true;'
```

For the inventory service, configure development user secrets. Replace the SQL password and port with your local values:

```powershell
dotnet user-secrets set --project src\Orders.Inventory.Service\Orders.Inventory.Service.csproj "ConnectionStrings:InventoryDb" "Server=127.0.0.1,1433;Database=Inventory;User Id=sa;Password=<local-password>;Encrypt=True;TrustServerCertificate=True"
dotnet user-secrets set --project src\Orders.Inventory.Service\Orders.Inventory.Service.csproj "ConnectionStrings:AzureServiceBus" "Endpoint=sb://localhost;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=SAS_KEY_VALUE;UseDevelopmentEmulator=true;"
```

In a separate session, select the Development environment and start the inventory consumer:

```powershell
$env:DOTNET_ENVIRONMENT = 'Development'
dotnet run --project src\Orders.Inventory.Service\Orders.Inventory.Service.csproj
```

The inventory host explicitly adds its user-secrets provider after environment variables, so secrets take precedence when both provide the same key. It also explicitly loads user secrets outside Development. User secrets are stored outside the project but are not encrypted; use them only for local development. Without matching user-secret entries, the service can use `ConnectionStrings__InventoryDb` and `ConnectionStrings__AzureServiceBus` environment variables instead.

In another configured session, start the API:

```powershell
dotnet run --project src\Orders.Api\Orders.Api.csproj --no-launch-profile --urls http://127.0.0.1:5187
```

CAP creates its own tables under `cap_orders` in the orders database and `cap_inventory` in the inventory database; the SQL login must have permission to create them. Application services do not run DbUp migrations. Both hosts require the emulator connection when starting. Application container definitions and automated startup ordering remain future work.

Focused tests cover the simulated availability decision and status transitions; broader automated testing remains deferred, and dedicated migration tests are not required.

References:

- [Azure Service Bus emulator overview and limitations](https://learn.microsoft.com/azure/service-bus-messaging/overview-emulator)
- [Run and configure the emulator locally](https://learn.microsoft.com/azure/service-bus-messaging/test-locally-with-service-bus-emulator)
- [CAP Azure Service Bus provider](https://github.com/dotnetcore/CAP/tree/master/src/DotNetCore.CAP.AzureServiceBus)
