using System.Text.Json;

namespace Project333.PvpServer.Notices;

// Operator notice shown on the client start screen (2026-12-08, CC-20261208-08).
// Edit the JSON file on the host; no restart is needed. Example:
// { "Message": "12월 10일 02:00~04:00 서버 점검이 있습니다.", "EndsAtUtc": "2026-12-09T19:00:00Z" }
// A missing, empty, invalid or expired file means "no notice".
public sealed class ServerNoticeProvider
{
    public const string FilePathConfigKey = "PROJECT333_NOTICE_FILE";
    public const string DefaultFileName = "server_notice.json";
    public const int MaxMessageLength = 200;

    private readonly string _filePath;
    private readonly object _gate = new();
    private DateTime _cachedWriteTimeUtc = DateTime.MinValue;
    private ServerNotice? _cached;

    public ServerNoticeProvider(string filePath)
    {
        _filePath = filePath;
    }

    public string FilePath => _filePath;

    public static string ResolveFilePath(IConfiguration configuration, string contentRootPath)
    {
        var configured = configuration[FilePathConfigKey];
        return string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(contentRootPath, DefaultFileName)
            : configured.Trim();
    }

    public ServerNotice? GetActiveNotice(DateTimeOffset nowUtc)
    {
        var notice = Load();
        if (notice == null) return null;
        if (notice.EndsAtUtc.HasValue && notice.EndsAtUtc.Value <= nowUtc) return null;
        return notice;
    }

    private ServerNotice? Load()
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                lock (_gate) { _cached = null; _cachedWriteTimeUtc = DateTime.MinValue; }
                return null;
            }

            var writeTime = File.GetLastWriteTimeUtc(_filePath);
            lock (_gate)
            {
                if (writeTime == _cachedWriteTimeUtc) return _cached;
            }

            var parsed = Parse(File.ReadAllText(_filePath));
            lock (_gate)
            {
                _cached = parsed;
                _cachedWriteTimeUtc = writeTime;
            }

            return parsed;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static ServerNotice? Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return null;
            var message = ReadString(root, "Message")?.Trim();
            if (string.IsNullOrWhiteSpace(message)) return null;
            if (message.Length > MaxMessageLength) message = message.Substring(0, MaxMessageLength);
            DateTimeOffset? endsAt = null;
            var endsText = ReadString(root, "EndsAtUtc");
            if (!string.IsNullOrWhiteSpace(endsText))
            {
                if (!DateTimeOffset.TryParse(endsText, out var parsedEnd)) return null;
                endsAt = parsedEnd.ToUniversalTime();
            }

            return new ServerNotice(message, endsAt);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? ReadString(JsonElement root, string name)
    {
        foreach (var property in root.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase) &&
                property.Value.ValueKind == JsonValueKind.String)
            {
                return property.Value.GetString();
            }
        }

        return null;
    }
}

public sealed record ServerNotice(string Message, DateTimeOffset? EndsAtUtc)
{
    public object ToStatusDto() => new
    {
        Message,
        EndsAtUtc = EndsAtUtc?.ToString("O") ?? string.Empty
    };
}
