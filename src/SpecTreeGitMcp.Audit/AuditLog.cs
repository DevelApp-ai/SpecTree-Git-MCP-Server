using System.Text;
using System.Text.Json;

using SpecTreeGitMcp.Domain;

namespace SpecTreeGitMcp.Audit;

public sealed class AuditLog : IDisposable
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly FileStream _stream;
    private readonly object _gate = new();

    public AuditLog(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var full = Path.GetFullPath(path);
        var dir = Path.GetDirectoryName(full);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        _stream = new FileStream(full, FileMode.Append, FileAccess.Write, FileShare.Read);
    }

    public void Append(AuditEntry entry)
    {
        var line = JsonSerializer.Serialize(entry, Options);
        var bytes = Encoding.UTF8.GetBytes(line + "\n");
        lock (_gate)
        {
            _stream.Write(bytes, 0, bytes.Length);
            _stream.Flush();
        }
    }

    public void Dispose()
    {
        _stream.Dispose();
        GC.SuppressFinalize(this);
    }
}