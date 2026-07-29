using System.Text.Json;
using DynamicCompoundCalculator.Export;
using DynamicCompoundCalculator.Models;
using Microsoft.Data.Sqlite;

namespace DynamicCompoundCalculator.Android.Services;

public interface IAndroidScenarioRepository
{
    Task InitializeAsync();
    Task<IReadOnlyList<CalculationScenario>> GetAllAsync();
    Task<CalculationScenario?> GetAsync(Guid id);
    Task SaveAsync(CalculationScenario scenario);
    Task DeleteAsync(Guid id);
    Task SaveResultAsync(SimulationResult result);
    Task<SimulationResult?> GetLatestResultAsync(Guid scenarioId);
}

/// <summary>Android 本地 SQLite 仓储。方案以 JSON 保存，兼顾兼容性与迁移便利。</summary>
public sealed class AndroidScenarioRepository : IAndroidScenarioRepository
{
    private readonly string _connectionString;
    private readonly ScenarioJsonSerializer _json;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _initialized;

    public AndroidScenarioRepository(ScenarioJsonSerializer json)
    {
        _json = json;
        SQLitePCL.Batteries_V2.Init();
        Directory.CreateDirectory(FileSystem.AppDataDirectory);
        var path = Path.Combine(FileSystem.AppDataDirectory, "dynamic-compound.db3");
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared
        }.ToString();
    }

    public async Task InitializeAsync()
    {
        if (_initialized) return;
        await _gate.WaitAsync();
        try
        {
            if (_initialized) return;
            await using var connection = await OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = """
                PRAGMA journal_mode=WAL;
                CREATE TABLE IF NOT EXISTS Scenarios (
                    Id TEXT PRIMARY KEY,
                    Name TEXT NOT NULL,
                    UpdatedAtTicks INTEGER NOT NULL,
                    Json TEXT NOT NULL
                );
                CREATE INDEX IF NOT EXISTS IX_Scenarios_UpdatedAtTicks ON Scenarios(UpdatedAtTicks DESC);
                CREATE TABLE IF NOT EXISTS LatestResults (
                    ScenarioId TEXT PRIMARY KEY,
                    CalculatedAtTicks INTEGER NOT NULL,
                    Json TEXT NOT NULL
                );
                """;
            await command.ExecuteNonQueryAsync();
            _initialized = true;
        }
        finally { _gate.Release(); }
    }

    public async Task<IReadOnlyList<CalculationScenario>> GetAllAsync()
    {
        await InitializeAsync();
        await using var connection = await OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Json FROM Scenarios ORDER BY UpdatedAtTicks DESC";
        await using var reader = await command.ExecuteReaderAsync();
        var list = new List<CalculationScenario>();
        while (await reader.ReadAsync())
        {
            try { list.Add(_json.Deserialize(reader.GetString(0))); }
            catch { /* 单条损坏记录不阻塞其他方案。 */ }
        }
        return list;
    }

    public async Task<CalculationScenario?> GetAsync(Guid id)
    {
        await InitializeAsync();
        await using var connection = await OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Json FROM Scenarios WHERE Id = $id";
        command.Parameters.AddWithValue("$id", id.ToString("D"));
        var value = await command.ExecuteScalarAsync();
        return value is string json ? _json.Deserialize(json) : null;
    }

    public async Task SaveAsync(CalculationScenario scenario)
    {
        await InitializeAsync();
        ScenarioJsonSerializer.NormalizeGraph(scenario);
        scenario.UpdatedAtUtc = DateTime.UtcNow;
        await _gate.WaitAsync();
        try
        {
            await using var connection = await OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = """
                INSERT INTO Scenarios(Id, Name, UpdatedAtTicks, Json)
                VALUES($id, $name, $ticks, $json)
                ON CONFLICT(Id) DO UPDATE SET Name=$name, UpdatedAtTicks=$ticks, Json=$json
                """;
            command.Parameters.AddWithValue("$id", scenario.Id.ToString("D"));
            command.Parameters.AddWithValue("$name", scenario.Name);
            command.Parameters.AddWithValue("$ticks", scenario.UpdatedAtUtc.Ticks);
            command.Parameters.AddWithValue("$json", _json.Serialize(scenario));
            await command.ExecuteNonQueryAsync();
        }
        finally { _gate.Release(); }
    }

    public async Task DeleteAsync(Guid id)
    {
        await InitializeAsync();
        await _gate.WaitAsync();
        try
        {
            await using var connection = await OpenAsync();
            await using var transaction = await connection.BeginTransactionAsync();
            foreach (var sql in new[] { "DELETE FROM LatestResults WHERE ScenarioId=$id", "DELETE FROM Scenarios WHERE Id=$id" })
            {
                await using var command = connection.CreateCommand();
                command.Transaction = (SqliteTransaction)transaction;
                command.CommandText = sql;
                command.Parameters.AddWithValue("$id", id.ToString("D"));
                await command.ExecuteNonQueryAsync();
            }
            await transaction.CommitAsync();
        }
        finally { _gate.Release(); }
    }

    public async Task SaveResultAsync(SimulationResult result)
    {
        await InitializeAsync();
        await _gate.WaitAsync();
        try
        {
            await using var connection = await OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = """
                INSERT INTO LatestResults(ScenarioId, CalculatedAtTicks, Json)
                VALUES($id, $ticks, $json)
                ON CONFLICT(ScenarioId) DO UPDATE SET CalculatedAtTicks=$ticks, Json=$json
                """;
            command.Parameters.AddWithValue("$id", result.ScenarioId.ToString("D"));
            command.Parameters.AddWithValue("$ticks", result.CalculatedAtUtc.Ticks);
            command.Parameters.AddWithValue("$json", JsonSerializer.Serialize(result));
            await command.ExecuteNonQueryAsync();
        }
        finally { _gate.Release(); }
    }

    public async Task<SimulationResult?> GetLatestResultAsync(Guid scenarioId)
    {
        await InitializeAsync();
        await using var connection = await OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Json FROM LatestResults WHERE ScenarioId=$id";
        command.Parameters.AddWithValue("$id", scenarioId.ToString("D"));
        var value = await command.ExecuteScalarAsync();
        return value is string json ? JsonSerializer.Deserialize<SimulationResult>(json) : null;
    }

    private async Task<SqliteConnection> OpenAsync()
    {
        var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        return connection;
    }
}
