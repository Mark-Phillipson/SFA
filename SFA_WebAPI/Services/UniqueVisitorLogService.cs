using System.Net;
using System.Text;

namespace SFA_WebAPI.Services;

public sealed class UniqueVisitorLogService
{
    private readonly string _logPath;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private HashSet<string>? _knownAddresses;

    public UniqueVisitorLogService(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var configuredPath = configuration["UniqueVisitorLogPath"];
        _logPath = string.IsNullOrWhiteSpace(configuredPath)
            ? Path.Combine(environment.ContentRootPath, "data", "unique-visitors.txt")
            : Path.IsPathRooted(configuredPath) ? configuredPath : Path.Combine(environment.ContentRootPath, configuredPath);
    }

    public async Task RecordAsync(string? ipAddress, CancellationToken cancellationToken = default)
    {
        if (!IPAddress.TryParse(ipAddress, out var parsedAddress) || IPAddress.IsLoopback(parsedAddress))
            return;

        if (parsedAddress.IsIPv4MappedToIPv6)
            parsedAddress = parsedAddress.MapToIPv4();

        var normalizedAddress = parsedAddress.ToString();

        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_knownAddresses == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_logPath)!);
                _knownAddresses = File.Exists(_logPath)
                    ? (await File.ReadAllLinesAsync(_logPath, cancellationToken)).ToHashSet(StringComparer.OrdinalIgnoreCase)
                    : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            }

            if (!_knownAddresses.Contains(normalizedAddress))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_logPath)!);
                await File.AppendAllTextAsync(_logPath, normalizedAddress + Environment.NewLine, Encoding.UTF8, cancellationToken);
                _knownAddresses.Add(normalizedAddress);
            }
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<int> GetCountAsync(CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_knownAddresses == null)
            {
                _knownAddresses = File.Exists(_logPath)
                    ? (await File.ReadAllLinesAsync(_logPath, cancellationToken)).ToHashSet(StringComparer.OrdinalIgnoreCase)
                    : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            }
            return _knownAddresses.Count;
        }
        finally
        {
            _lock.Release();
        }
    }
}
