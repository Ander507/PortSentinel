using Microsoft.Win32;
using PortSentinel.Models;

namespace PortSentinel.Services;

public class StartupRegistryService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "PortSentinel";

    public bool IsRegistered()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
            var value = key?.GetValue(ValueName) as string;
            return !string.IsNullOrWhiteSpace(value);
        }
        catch (Exception ex)
        {
            LogService.Error("Failed to read startup registry key.", ex);
            return false;
        }
    }

    public void SetEnabled(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
                ?? Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);

            if (key is null)
            {
                throw new InvalidOperationException("Could not open Run registry key.");
            }

            if (enabled)
            {
                var exePath = Environment.ProcessPath
                    ?? throw new InvalidOperationException("Could not resolve application path.");
                key.SetValue(ValueName, $"\"{exePath}\"");
            }
            else
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
            }
        }
        catch (Exception ex)
        {
            LogService.Error("Failed to update startup registry key.", ex);
            throw;
        }
    }

    public void Apply(AppSettings settings)
    {
        var registered = IsRegistered();
        if (registered == settings.StartWithWindows)
        {
            return;
        }

        SetEnabled(settings.StartWithWindows);
    }
}
