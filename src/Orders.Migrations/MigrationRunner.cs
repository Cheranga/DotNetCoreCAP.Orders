using System.Reflection;
using DbUp;
using DbUp.Engine;

namespace Orders.Migrations;

/// <summary>Runs the ordered, embedded SQL Server migrations.</summary>
public static class MigrationRunner
{
    /// <summary>Applies pending scripts to an existing database using the shared migration journal.</summary>
    /// <param name="connectionString">Connection string for the target database.</param>
    /// <returns>The DbUp upgrade result, including any error and scripts applied.</returns>
    public static DatabaseUpgradeResult Upgrade(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        return DeployChanges.To
            .SqlDatabase(connectionString)
            .WithScriptsEmbeddedInAssembly(Assembly.GetExecutingAssembly())
            .JournalToSqlTable("dbo", "SchemaVersions")
            .WithTransactionPerScript()
            .LogToConsole()
            .Build()
            .PerformUpgrade();
    }
}
