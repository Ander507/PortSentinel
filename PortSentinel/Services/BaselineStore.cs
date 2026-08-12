using System.Text.Json;
using PortSentinel.Models;

namespace PortSentinel.Services;

public class BaselineStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public Baseline? Load()
    {
        try
        {
            AppPaths.EnsureDirectories();
            if (!File.Exists(AppPaths.BaselineFile))
            {
                return null;
            }

            var json = File.ReadAllText(AppPaths.BaselineFile);
            return JsonSerializer.Deserialize<Baseline>(json, JsonOptions);
        }
        catch (Exception ex)
        {
            LogService.Error("Failed to load baseline.", ex);
            return null;
        }
    }

    public void Save(Baseline baseline)
    {
        try
        {
            AppPaths.EnsureDirectories();
            var json = JsonSerializer.Serialize(baseline, JsonOptions);
            File.WriteAllText(AppPaths.BaselineFile, json);
        }
        catch (Exception ex)
        {
            LogService.Error("Failed to save baseline.", ex);
        }
    }
}
