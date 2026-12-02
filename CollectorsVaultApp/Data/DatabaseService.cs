using System.Data;
using System.Text.Json;
using MySqlConnector;

namespace CollectorsVaultApp.Data;

public sealed class DatabaseService
{
    private string _connectionString;
    private readonly string _configPath;

    public DatabaseService()
    {
        _configPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        _connectionString = LoadConnectionString();
    }

    public string ConnectionString => _connectionString;

    private string LoadConnectionString()
    {
        string? envConn = Environment.GetEnvironmentVariable("COLLECTORS_VAULT_DB_CONN");
        if (!string.IsNullOrWhiteSpace(envConn))
        {
            return envConn;
        }

        if (File.Exists(_configPath))
        {
            try
            {
                using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(_configPath));
                if (doc.RootElement.TryGetProperty("ConnectionStrings", out JsonElement csSection) &&
                    csSection.TryGetProperty("CollectorsVaultDb", out JsonElement connElem))
                {
                    string? val = connElem.GetString();
                    if (!string.IsNullOrWhiteSpace(val))
                    {
                        return val;
                    }
                }
            }
            catch
            {
            }
        }

        return "Server=localhost;Port=3306;Database=collectors_vault_db;Uid=root;Pwd=;";
    }

    public void UpdateConnectionString(string newConnectionString)
    {
        _connectionString = newConnectionString;
        try
        {
            var payload = new
            {
                ConnectionStrings = new
                {
                    CollectorsVaultDb = newConnectionString
                }
            };
            string json = JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_configPath, json);
        }
        catch
        {
        }
    }

    public bool TestConnection(out string errorMessage)
    {
        try
        {
            using var conn = new MySqlConnection(_connectionString);
            conn.Open();
            errorMessage = string.Empty;
            return true;
        }
        catch (Exception ex)
        {
            errorMessage = ex.Message;
            return false;
        }
    }

    public DataTable QueryTable(string sql, params MySqlParameter[] parameters)
    {
        using var conn = new MySqlConnection(_connectionString);
        conn.Open();
        using var cmd = new MySqlCommand(sql, conn);
        if (parameters.Length > 0)
        {
            cmd.Parameters.AddRange(parameters);
        }
        using var adapter = new MySqlDataAdapter(cmd);
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }

    public object? ExecuteScalar(string sql, params MySqlParameter[] parameters)
    {
        using var conn = new MySqlConnection(_connectionString);
        conn.Open();
        using var cmd = new MySqlCommand(sql, conn);
        if (parameters.Length > 0)
        {
            cmd.Parameters.AddRange(parameters);
        }
        return cmd.ExecuteScalar();
    }

    public int ExecuteNonQuery(string sql, params MySqlParameter[] parameters)
    {
        using var conn = new MySqlConnection(_connectionString);
        conn.Open();
        using var cmd = new MySqlCommand(sql, conn);
        if (parameters.Length > 0)
        {
            cmd.Parameters.AddRange(parameters);
        }
        return cmd.ExecuteNonQuery();
    }

    public void ExecuteTransaction(Action<MySqlConnection, MySqlTransaction> work)
    {
        using var conn = new MySqlConnection(_connectionString);
        conn.Open();
        using MySqlTransaction tx = conn.BeginTransaction();
        try
        {
            work(conn, tx);
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }
}
