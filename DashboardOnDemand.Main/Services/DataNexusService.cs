using System;
using System.Collections.Generic;
using System.Text.Json;

namespace DashboardOnDemand.Main.Services
{
    public class DataNexusService
    {
        public event Action<string, string> DataReceived;
        public event Action<string> QueryRequested; // Signal a request to run SQL
        
        private readonly Dictionary<string, string> _latestJsonCache = new Dictionary<string, string>();

        public void ProcessJson(string json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                // Check for Proactive AI Queries
                if (root.ValueKind == JsonValueKind.Object && 
                    root.TryGetProperty("action", out var action) && 
                    action.GetString() == "query" &&
                    root.TryGetProperty("sql", out var sql))
                {
                    QueryRequested?.Invoke(sql.GetString());
                    return; // Don't process as standard data yet
                }

                string dataType = "unknown";
                
                // Smart detection of data type
                if (root.ValueKind == JsonValueKind.Object)
                {
                    foreach (var prop in root.EnumerateObject())
                    {
                        if (prop.Value.ValueKind == JsonValueKind.Array)
                        {
                            dataType = prop.Name;
                            break;
                        }
                    }
                }

                _latestJsonCache[dataType] = json;
                DataReceived?.Invoke(dataType, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error processing AI JSON: {ex.Message}");
            }
        }

        public string GetLatestData(string type)
        {
            return _latestJsonCache.ContainsKey(type) ? _latestJsonCache[type] : null;
        }
    }
}
