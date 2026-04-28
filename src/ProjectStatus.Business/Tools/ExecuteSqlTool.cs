using System.Data;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using ProjectStatus.Data;

namespace ProjectStatus.Business.Tools;

public sealed class ExecuteSqlTool : IChatTool
{
    private readonly AppDbContext _db;

    public ExecuteSqlTool(AppDbContext db) => _db = db;

    public string Name => "execute_sql";

    public ToolDefinition Definition => new(
        "execute_sql",
        "Execute a read-only SQL SELECT query against the SQLite database. Returns results as a JSON array (max 200 rows).",
        new JsonObject
        {
            ["type"] = "object",
            ["properties"] = new JsonObject
            {
                ["sql"] = new JsonObject
                {
                    ["type"] = "string",
                    ["description"] = "A valid SQLite SELECT statement. Only SELECT is permitted."
                }
            },
            ["required"] = new JsonArray("sql")
        });

    public async Task<string> ExecuteAsync(JsonElement input, CancellationToken ct)
    {
        if (!input.TryGetProperty("sql", out var sqlElem) || sqlElem.ValueKind != JsonValueKind.String)
            return "Error: 'sql' property is required and must be a string.";

        var sql = sqlElem.GetString()!;
        try { GuardSql(sql); }
        catch (InvalidOperationException ex) { return $"Error: {ex.Message}"; }

        var conn = _db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync(ct);

        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;

        try
        {
            using var reader = await cmd.ExecuteReaderAsync(ct);
            var results = new JsonArray();
            var count = 0;

            while (await reader.ReadAsync(ct) && count < 200)
            {
                var row = new JsonObject();
                for (var i = 0; i < reader.FieldCount; i++)
                {
                    var colName = reader.GetName(i);
                    if (reader.IsDBNull(i))
                    {
                        row[colName] = null;
                    }
                    else
                    {
                        var val = reader.GetValue(i);
                        row[colName] = val switch
                        {
                            long l   => JsonValue.Create(l),
                            int n    => JsonValue.Create(n),
                            double d => JsonValue.Create(d),
                            bool b   => JsonValue.Create(b),
                            _        => JsonValue.Create(val.ToString())
                        };
                    }
                }
                results.Add(row);
                count++;
            }

            return results.ToJsonString();
        }
        catch (Exception ex)
        {
            return $"SQL error: {ex.Message}";
        }
    }

    internal static void GuardSql(string sql)
    {
        var lower = sql.ToLowerInvariant();
        string[] forbidden = ["insert", "update", "delete", "drop", "alter", "create", "truncate", "attach", "pragma"];
        foreach (var kw in forbidden)
        {
            // Use word-boundary style check: keyword must be standalone (not mid-word)
            var idx = 0;
            while ((idx = lower.IndexOf(kw, idx, StringComparison.Ordinal)) >= 0)
            {
                var before = idx == 0 || !char.IsLetterOrDigit(lower[idx - 1]);
                var after  = idx + kw.Length >= lower.Length || !char.IsLetterOrDigit(lower[idx + kw.Length]);
                if (before && after)
                    throw new InvalidOperationException($"Forbidden SQL keyword: '{kw}'");
                idx += kw.Length;
            }
        }

        if (!lower.TrimStart().StartsWith("select"))
            throw new InvalidOperationException("Only SELECT statements are allowed.");
    }
}
