using System.Diagnostics;

namespace MESFramework.Module.Log.ViewModels;

internal static class LogPathLauncher
{
    public static void Open(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return;

        Directory.CreateDirectory(path);
        Process.Start(new ProcessStartInfo
        {
            FileName = path,
            UseShellExecute = true
        });
    }
}
