using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;

namespace DashboardOnDemand.Main.Services
{
    public class DatabaseService
    {
        private readonly string _baseConnectionString;

        public DatabaseService(string baseConnectionString)
        {
            _baseConnectionString = baseConnectionString;
        }

        private string GetConnectionString(string databaseName)
        {
            var builder = new SqlConnectionStringBuilder(_baseConnectionString);
            if (!string.IsNullOrEmpty(databaseName))
            {
                builder.InitialCatalog = databaseName;
            }
            return builder.ConnectionString;
        }

        public List<string> GetDatabases()
        {
            var dbs = new List<string>();
            try
            {
                using var conn = new SqlConnection(_baseConnectionString);
                conn.Open();
                // Exclude system databases and order by name
                var cmd = new SqlCommand("SELECT name FROM sys.databases WHERE state = 0 AND database_id > 4 ORDER BY name", conn);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    dbs.Add(reader.GetString(0));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"DB Error: {ex.Message}");
            }
            return dbs;
        }

        public List<string> GetTables(string databaseName)
        {
            var tables = new List<string>();
            try
            {
                using var conn = new SqlConnection(GetConnectionString(databaseName));
                conn.Open();
                var cmd = new SqlCommand("SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE' ORDER BY TABLE_NAME", conn);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    tables.Add(reader.GetString(0));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"DB Error for {databaseName}: {ex.Message}");
            }
            return tables;
        }

        public string GetSchemaContext(string databaseName, string tableName = null)
        {
            if (string.IsNullOrEmpty(databaseName)) return "No database selected.";

            var schema = $"DB CONTEXT: {databaseName}\n";
            schema += "DATABASE SCHEMA:\n";

            try
            {
                using var conn = new SqlConnection(GetConnectionString(databaseName));
                conn.Open();
                
                string query = @"
                    SELECT t.TABLE_NAME, c.COLUMN_NAME, c.DATA_TYPE 
                    FROM INFORMATION_SCHEMA.TABLES t
                    JOIN INFORMATION_SCHEMA.COLUMNS c ON t.TABLE_NAME = c.TABLE_NAME
                    WHERE t.TABLE_TYPE = 'BASE TABLE'";

                if (!string.IsNullOrEmpty(tableName))
                {
                    query += $" AND t.TABLE_NAME = '{tableName}'";
                }

                query += " ORDER BY t.TABLE_NAME, c.ORDINAL_POSITION";

                var cmd = new SqlCommand(query, conn);

                using var reader = cmd.ExecuteReader();
                string currentTable = "";
                while (reader.Read())
                {
                    string tName = reader.GetString(0);
                    if (tName != currentTable)
                    {
                        schema += $"\nTable: {tName}\n";
                        currentTable = tName;
                    }
                    schema += $" - {reader.GetString(1)} ({reader.GetString(2)})\n";
                }
            }
            catch (Exception ex)
            {
                schema += $"Error fetching schema from {databaseName}: {ex.Message}";
            }
            return schema;
        }
        public string ExecuteQuery(string databaseName, string sql)
        {
            try
            {
                using var conn = new SqlConnection(GetConnectionString(databaseName));
                conn.Open();
                var cmd = new SqlCommand(sql, conn);
                using var reader = cmd.ExecuteReader();
                
                var results = new List<Dictionary<string, object>>();
                while (reader.Read())
                {
                    var row = new Dictionary<string, object>();
                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                    }
                    results.Add(row);
                }
                
                return System.Text.Json.JsonSerializer.Serialize(new { results = results });
            }
            catch (Exception ex)
            {
                return System.Text.Json.JsonSerializer.Serialize(new { error = ex.Message });
            }
        }
    }
}
