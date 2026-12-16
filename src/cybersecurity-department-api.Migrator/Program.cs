using System.Text.Json;
using Npgsql;

namespace CybersecurityDepartment.Migrator;

internal static class Program
{
    private static async Task<int> Main()
    {
        try
        {
            var connectionString = ReadConnectionString();
            var sqlDirectory = Path.Combine(AppContext.BaseDirectory, "sql");

            if (!Directory.Exists(sqlDirectory))
            {
                Console.Error.WriteLine($"Каталог с SQL-скриптами не найден: {sqlDirectory}");
                return 1;
            }

            var scripts = Directory
                .GetFiles(sqlDirectory, "*.sql", SearchOption.TopDirectoryOnly)
                .OrderBy(path => Path.GetFileName(path), StringComparer.Ordinal)
                .ToList();

            if (scripts.Count == 0)
            {
                Console.WriteLine("SQL-скрипты для применения не найдены.");
                return 0;
            }

            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();

            await EnsureMigrationsTableAsync(connection);

            var applied = await GetAppliedMigrationsAsync(connection);
            var appliedCount = 0;

            foreach (var scriptPath in scripts)
            {
                var scriptName = Path.GetFileName(scriptPath);

                if (applied.Contains(scriptName))
                {
                    Console.WriteLine($"[SKIP] {scriptName} — уже применён");
                    continue;
                }

                Console.WriteLine($"[RUN ] {scriptName}");
                var sql = await File.ReadAllTextAsync(scriptPath);

                try
                {
                    await using var command = new NpgsqlCommand(sql, connection);
                    await command.ExecuteNonQueryAsync();

                    await using var insertCommand = new NpgsqlCommand(
                        "INSERT INTO schema_migrations (script_name) VALUES (@name);",
                        connection);
                    insertCommand.Parameters.AddWithValue("name", scriptName);
                    await insertCommand.ExecuteNonQueryAsync();

                    appliedCount++;
                    Console.WriteLine($"[ OK ] {scriptName}");
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"[FAIL] {scriptName}: {ex.Message}");
                    return 1;
                }
            }

            Console.WriteLine($"Готово. Применено миграций: {appliedCount}.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Ошибка мигратора: {ex.Message}");
            return 1;
        }
    }

    private static string ReadConnectionString()
    {
        var fromEnvironment = Environment.GetEnvironmentVariable("ConnectionStrings__Postgres");
        if (!string.IsNullOrWhiteSpace(fromEnvironment))
        {
            return fromEnvironment;
        }

        var settingsPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(settingsPath))
        {
            throw new FileNotFoundException("Файл настроек не найден.", settingsPath);
        }

        using var document = JsonDocument.Parse(File.ReadAllText(settingsPath));
        var connectionString = document.RootElement
            .GetProperty("ConnectionStrings")
            .GetProperty("Postgres")
            .GetString();

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "В appsettings.json не задана строка подключения ConnectionStrings:Postgres.");
        }

        return connectionString;
    }

    private static async Task EnsureMigrationsTableAsync(NpgsqlConnection connection)
    {
        const string sql = """
            CREATE TABLE IF NOT EXISTS schema_migrations (
                id BIGSERIAL PRIMARY KEY,
                script_name TEXT NOT NULL UNIQUE,
                applied_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
            );
            """;

        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<HashSet<string>> GetAppliedMigrationsAsync(NpgsqlConnection connection)
    {
        var result = new HashSet<string>(StringComparer.Ordinal);

        await using var command = new NpgsqlCommand("SELECT script_name FROM schema_migrations;", connection);
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            result.Add(reader.GetString(0));
        }

        return result;
    }
}
