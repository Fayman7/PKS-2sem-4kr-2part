using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ProductionManagementSystem.Data;

public static class DbInitializer
{
    private static readonly (string Name, string AddSql)[] WorkOrderColumnUpgrades =
    [
        ("CompletedMinutesBeforePause", "ALTER TABLE WorkOrders ADD COLUMN CompletedMinutesBeforePause REAL NOT NULL DEFAULT 0"),
        ("TotalProductionMinutes", "ALTER TABLE WorkOrders ADD COLUMN TotalProductionMinutes REAL NOT NULL DEFAULT 0"),
        ("ProductionPausedAt", "ALTER TABLE WorkOrders ADD COLUMN ProductionPausedAt TEXT NULL"),
        ("LastResumeAt", "ALTER TABLE WorkOrders ADD COLUMN LastResumeAt TEXT NULL")
    ];

    public static void Initialize(ApplicationDbContext db, ILogger? logger = null)
    {
        db.Database.EnsureCreated();
        ApplySchemaUpdates(db, logger);
        SeedData.Initialize(db);
    }

    private static void ApplySchemaUpdates(ApplicationDbContext db, ILogger? logger)
    {
        var connection = db.Database.GetDbConnection();
        var mustClose = connection.State != System.Data.ConnectionState.Open;
        if (mustClose)
            connection.Open();

        try
        {
            if (!TableExists(connection, "WorkOrders"))
                return;

            foreach (var (name, addSql) in WorkOrderColumnUpgrades)
            {
                if (ColumnExists(connection, "WorkOrders", name))
                    continue;

                logger?.LogInformation("Обновление схемы: добавление колонки WorkOrders.{Column}", name);
                using var cmd = connection.CreateCommand();
                cmd.CommandText = addSql;
                cmd.ExecuteNonQuery();
            }

            using var backfill = connection.CreateCommand();
            backfill.CommandText = """
                UPDATE WorkOrders
                SET TotalProductionMinutes = MAX(
                    1,
                    (julianday(EstimatedEndDate) - julianday(StartDate)) * 24 * 60
                )
                WHERE TotalProductionMinutes <= 0;
                """;
            backfill.ExecuteNonQuery();
        }
        finally
        {
            if (mustClose)
                connection.Close();
            SqliteConnection.ClearAllPools();
        }
    }

    private static bool TableExists(System.Data.Common.DbConnection connection, string table) 
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name=$name";
        cmd.Parameters.Add(new SqliteParameter("$name", table));
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    private static bool ColumnExists(System.Data.Common.DbConnection connection, string table, string column)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM pragma_table_info($table) WHERE name=$name";
        cmd.Parameters.Add(new SqliteParameter("$table", table));
        cmd.Parameters.Add(new SqliteParameter("$name", column));
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }
}
