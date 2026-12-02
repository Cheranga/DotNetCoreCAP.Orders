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

SQL Server's health check runs a query with `sqlcmd`, using `SQLCMDPASSWORD` set to the same value as `MSSQL_SA_PASSWORD`. Compose starts SQL Server before the emulator without waiting for health; the emulator checks its own SQL dependency during startup. Check emulator readiness at `http://localhost:5300/health` before connecting. Stop the local stack with the corresponding `compose ... down` command.

## Database Migrations

The current scripts describe the reservation-based demo. Each service uses its own EF Core context and CAP storage schema in the shared database.

Run migrations **before starting either application**. Compose starts the migration container during normal startup after SQL Server becomes healthy; it runs once and exits. The applications do not apply migrations on startup. The runner requires permission to create the target database if it does not exist and to create schemas, tables, and indexes.

To run the migration container, use the following command. Compose starts SQL Server if needed and waits for its health check to pass; it supplies the connection settings for the `Orders` database and the SQL Server password from `deploy/.env`:

```powershell
podman compose --env-file deploy/.env -f deploy/compose.yaml run --build --rm migrations
```

Use `docker compose` instead if you have Docker. The command above can also run migrations independently of normal startup. If SQL Server fails its health check or migrations fail, the command exits nonzero. The runner adds the separately supplied password using `SqlConnectionStringBuilder`, which handles special characters in the password. The SQL login must have permission to create the target database and its objects. When using `compose up -d`, check the migration container's exit status and logs before starting the applications; detached startup does not report migration completion.

Alternatively, run the migration application on the host. Set `ConnectionStrings__Orders` using the host port and local SQL Server password, then run:

```powershell
# Replace <local-password> and the port with your local values.
$env:ConnectionStrings__Orders = 'Server=127.0.0.1,1433;Database=Orders;User Id=sa;Password=<local-password>;Encrypt=True;TrustServerCertificate=True'
dotnet run --project src\Orders.Migrations\Orders.Migrations.csproj
```

The runner rejects missing connection strings and SQL Server system databases, and exits nonzero on failure. Do not commit credentials. Configure the API's `ConnectionStrings__OrdersDb` and the inventory service's `ConnectionStrings__InventoryDb` to point to this same `Orders` database; they use separate schemas.

DbUp applies embedded scripts in numeric order, one transaction per script, and records completed scripts in `dbo.SchemaVersions`:

1. `001_CreateSchemas.sql` creates the `orders` and `inventory` schemas when absent.
2. `002_CreateOrders.sql` creates orders, order lines, and order-side processed events.
3. `003_CreateInventory.sql` creates reservations and inventory-side processed events.

No inventory seed data is required: the demo uses a quantity-based reservation rule rather than stock levels.

Rerunning migrations skips journaled scripts and does not reset existing records. For subsequent changes after applying the scripts, add a new numbered script rather than editing an applied script.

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
dotnet user-secrets set --project src\Orders.Inventory.Service\Orders.Inventory.Service.csproj "ConnectionStrings:InventoryDb" "Server=127.0.0.1,1433;Database=Orders;User Id=sa;Password=<local-password>;Encrypt=True;TrustServerCertificate=True"
dotnet user-secrets set --project src\Orders.Inventory.Service\Orders.Inventory.Service.csproj "ConnectionStrings:AzureServiceBus" "Endpoint=sb://localhost;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=SAS_KEY_VALUE;UseDevelopmentEmulator=true;"
```

In a separate session, select the Development environment and start the inventory consumer:

```powershell
$env:DOTNET_ENVIRONMENT = 'Development'
dotnet run --project src\Orders.Inventory.Service\Orders.Inventory.Service.csproj
```

`Host.CreateApplicationBuilder` loads user secrets only in Development. Environment variables override user secrets and can be used instead; in other environments, supply the two `ConnectionStrings__InventoryDb` and `ConnectionStrings__AzureServiceBus` variables. User secrets are stored outside the project but are not encrypted; use them only for local development.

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
