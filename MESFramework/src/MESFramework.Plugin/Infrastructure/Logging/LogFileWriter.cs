using System.Text;

namespace MESFramework.Infrastructure.Logging;

/// <summary>
/// 按分类、日期、小时结构化存储日志文件
/// 目录结构: Logs/{category}/yyyy-MM-dd/HH.log
/// </summary>
public class LogFileWriter : IDisposable
{
    private readonly string _baseDir;
    private readonly object _lock = new();
    private string _currentPath = "";
    private StreamWriter? _writer;

    public LogFileWriter(string baseDir)
    {
        _baseDir = baseDir;
    }

    public string GetLogDirectory(string category = "")
    {
        var path = string.IsNullOrWhiteSpace(category)
            ? Path.Combine(_baseDir, "Logs")
            : Path.Combine(_baseDir, "Logs", category);

        Directory.CreateDirectory(path);
        return path;
    }

    public void Write(DateTime timestamp, string level, string message, string category)
    {
        var expectedPath = GetFilePath(timestamp, category);

        lock (_lock)
        {
            if (_currentPath != expectedPath)
            {
                _writer?.Dispose();
                _writer = null;
                _currentPath = "";

                var dir = Path.GetDirectoryName(expectedPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                _writer = new StreamWriter(expectedPath, append: true, Encoding.UTF8);
                _currentPath = expectedPath;
            }

            _writer?.WriteLine($"[{timestamp:yyyy-MM-dd HH:mm:ss.fff}] [{level}] {message}");
            _writer?.Flush();
        }
    }

    private string GetFilePath(DateTime timestamp, string category)
    {
        var dateDir = timestamp.ToString("yyyy-MM-dd");
        var hourFile = timestamp.ToString("HH") + ".log";
        return Path.Combine(GetLogDirectory(category), dateDir, hourFile);
    }

    public void Dispose()
    {
        lock (_lock)
        {
            _writer?.Dispose();
            _writer = null;
        }
    }
}
