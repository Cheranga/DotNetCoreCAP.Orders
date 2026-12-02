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

- `ConnectionStrings__Orders` and `ConnectionStrings__Inventory` with the local SQL Server connection string (`Server=127.0.0.1,<SQLSERVER_HOST_PORT>`).
- `AzureServiceBus__ConnectionString` with `Endpoint=sb://localhost;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=SAS_KEY_VALUE;UseDevelopmentEmulator=true;`.

When application containers are attached to this Compose network, use `sqlserver` as the SQL Server host and `servicebus-emulator` as the Service Bus endpoint host. The emulator's static key is for local development only.

The database connection strings use SQL authentication with the local SA account. Do not check real passwords into source control.

## CAP and Emulator Compatibility

CAP's Azure Service Bus provider uses `Azure.Messaging.ServiceBus` 7.20.1, the SDK version Microsoft documents as supporting the emulator. The emulator supports AMQP over TCP (not AMQP WebSockets). Configure CAP with `AutoProvision = false` for this emulator setup: CAP otherwise uses its administration client against the default HTTP management port, whereas the emulator's management API is on port 5300. `Config.json` therefore pre-creates the CAP `cap` topic and the `orders-api.v1` and `orders-inventory-service.v1` subscriptions. CAP appends `.v1` to consumer group names; keep the base group names in code aligned with these configured subscriptions.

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

Compose starts SQL Server before the emulator but does not wait for SQL Server to be ready. The emulator waits and checks its SQL dependency during startup; check emulator readiness at `http://localhost:5300/health` before connecting. Stop the local stack with the corresponding `compose ... down` command.

## Database Migrations

The current scripts describe the reservation-based demo. Each service uses its own EF Core context and CAP storage schema in the shared database.

Start SQL Server first, then run migrations **before starting either application**. The runner is a separate command; the applications do not apply migrations on startup. It requires permission to create the target database if it does not exist and to create schemas, tables, and indexes.

Set `ConnectionStrings__Orders` in your shell to the shared database connection string using your local SQL Server password and port, then run:

```powershell
# Replace <local-password> and the port with your local values.
$env:ConnectionStrings__Orders = 'Server=127.0.0.1,1433;Database=Orders;User Id=sa;Password=<local-password>;Encrypt=True;TrustServerCertificate=True'
dotnet run --project src\Orders.Migrations\Orders.Migrations.csproj
```

The runner rejects missing connection strings and SQL Server system databases, and exits nonzero on failure. Do not commit credentials. Configure `ConnectionStrings__Orders` and `ConnectionStrings__Inventory` to point to this same `Orders` database; they use separate schemas.

DbUp applies embedded scripts in numeric order, one transaction per script, and records completed scripts in `dbo.SchemaVersions`:

1. `001_CreateSchemas.sql` creates the `orders` and `inventory` schemas when absent.
2. `002_CreateOrders.sql` creates orders, order lines, and order-side processed events.
3. `003_CreateInventory.sql` creates reservations and inventory-side processed events.

No inventory seed data is required: the demo uses a quantity-based reservation rule rather than stock levels.

Rerunning migrations skips journaled scripts and does not reset existing records. The initial scripts were revised during development; if the earlier stock-based scripts were already applied to a database, DbUp will not rerun them and that database will not match this schema. Use a new database for this draft or create an explicit upgrade migration; do not delete existing data without reviewing it. For subsequent changes, add a new numbered script rather than editing an applied script. SKU and event ID comparisons use a case-sensitive binary collation; the schema reserves up to 128 characters for SKUs and event IDs and 256 for customer IDs. The API and event handlers must validate and normalize inputs consistently with these limits and comparisons.

The existing tables retain primary keys, foreign keys, and uniqueness constraints but omit SQL check constraints. Application validation and processing must enforce business rules; the database alone does not enforce them.

The scripts use `datetimeoffset` for timestamps and a string order status. EF Core maps the `OrderStatus` enum to that stored string.

## Run the services on the host

After migrations complete, configure both connection strings and the emulator connection in **each** PowerShell session that starts a service. Replace the password and port with your local values:

```powershell
$env:ConnectionStrings__Orders = 'Server=127.0.0.1,1433;Database=Orders;User Id=sa;Password=<local-password>;Encrypt=True;TrustServerCertificate=True'
$env:ConnectionStrings__Inventory = $env:ConnectionStrings__Orders
$env:AzureServiceBus__ConnectionString = 'Endpoint=sb://localhost;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=SAS_KEY_VALUE;UseDevelopmentEmulator=true;'
```

In one session, start the inventory consumer:

```powershell
dotnet run --project src\Orders.Inventory.Service\Orders.Inventory.Service.csproj
```

In another configured session, start the API:

```powershell
dotnet run --project src\Orders.Api\Orders.Api.csproj --no-launch-profile --urls http://127.0.0.1:5187
```

CAP creates its own tables under `cap_orders` and `cap_inventory`; the SQL login must have permission to create them. Application services do not run DbUp migrations. Both hosts require the emulator connection when starting. Application container definitions and automated startup ordering remain future work.

Automated testing will be addressed later; dedicated migration tests are not required.

References:

- [Azure Service Bus emulator overview and limitations](https://learn.microsoft.com/azure/service-bus-messaging/overview-emulator)
- [Run and configure the emulator locally](https://learn.microsoft.com/azure/service-bus-messaging/test-locally-with-service-bus-emulator)
- [CAP Azure Service Bus provider](https://github.com/dotnetcore/CAP/tree/master/src/DotNetCore.CAP.AzureServiceBus)
