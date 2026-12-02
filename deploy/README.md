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

The emulator is a development/test-only service. It does not preserve broker entities or messages when its container restarts, and Microsoft recommends sequential test scenarios. The Testcontainers integration fixture must start the SQL Server dependency and emulator together, wait for emulator health at `/health`, and avoid parallel test suites sharing the same emulator namespace. Testcontainers' `Testcontainers.MsSql` module only provides SQL Server; use a generic Testcontainers container for the emulator and mount the same `Config.json`.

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

References:

- [Azure Service Bus emulator overview and limitations](https://learn.microsoft.com/azure/service-bus-messaging/overview-emulator)
- [Run and configure the emulator locally](https://learn.microsoft.com/azure/service-bus-messaging/test-locally-with-service-bus-emulator)
- [CAP Azure Service Bus provider](https://github.com/dotnetcore/CAP/tree/master/src/DotNetCore.CAP.AzureServiceBus)
