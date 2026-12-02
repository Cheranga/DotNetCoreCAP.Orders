using DbUp;
using Microsoft.Data.SqlClient;
using Orders.Migrations;

var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Orders");
if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine("ConnectionStrings__Orders must contain the target SQL Server database connection string.");
    return 1;
}

SqlConnectionStringBuilder connection;
try
{
    connection = new SqlConnectionStringBuilder(connectionString);
}
catch (ArgumentException)
{
    Console.Error.WriteLine("ConnectionStrings__Orders is not a valid SQL Server connection string.");
    return 1;
}

if (string.IsNullOrWhiteSpace(connection.InitialCatalog) ||
    new[] { "master", "model", "msdb", "tempdb" }
        .Contains(connection.InitialCatalog, StringComparer.OrdinalIgnoreCase))
{
    Console.Error.WriteLine("ConnectionStrings__Orders must specify a non-system target database.");
    return 1;
}

try
{
    EnsureDatabase.For.SqlDatabase(connectionString);
    var result = MigrationRunner.Upgrade(connectionString);
    if (!result.Successful)
    {
        Console.Error.WriteLine($"Database migration failed: {result.Error}");
        return 1;
    }

    Console.WriteLine($"Database migrations completed. Applied {result.Scripts.Count()} script(s).");
    return 0;
}
catch (SqlException exception)
{
    Console.Error.WriteLine($"Could not prepare the target database: {exception.Message}");
    return 1;
}
