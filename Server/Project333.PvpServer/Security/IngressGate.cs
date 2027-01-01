using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;

namespace Project333.PvpServer.Security;

// No waiting queue. Only addresses with a live lease occupy the map.
public sealed class IngressGate
{
    private readonly object _gate = new();
    private readonly Dictionary<IPAddress, int> _active = new();
    private readonly int _globalLimit;
    private readonly int _addressLimit;
    private int _total;

    public IngressGate(int globalLimit, int addressLimit)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(globalLimit);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(addressLimit);
        _globalLimit = globalLimit;
        _addressLimit = addressLimit;
    }

    public static void ConfigureProxy(ForwardedHeadersOptions options)
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = 1;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
        options.KnownProxies.Add(IPAddress.Loopback);
        options.KnownProxies.Add(IPAddress.IPv6Loopback);
    }

    public static IPAddress Address(HttpContext context)
    {
        var ip = context.Connection.RemoteIpAddress ?? IPAddress.None;
        return ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip;
    }

    public IDisposable? TryEnter(HttpContext context)
    {
        var ip = Address(context);
        lock (_gate)
        {
            int used = _active.GetValueOrDefault(ip);
            if (_total >= _globalLimit || used >= _addressLimit) return null;
            _active[ip] = used + 1;
            _total++;
            return new Slot(this, ip);
        }
    }

    private void Release(IPAddress ip)
    {
        lock (_gate)
        {
            if (--_active[ip] == 0) _active.Remove(ip);
            _total--;
        }
    }

    private sealed class Slot(IngressGate owner, IPAddress ip) : IDisposable
    {
        private IngressGate? _owner = owner;
        public void Dispose() => Interlocked.Exchange(ref _owner, null)?.Release(ip);
    }
}

// Bound the address table by the global minute budget. Counts never contain client text.
public sealed class CallbackIngress(int perMinute = 1200, int perAddress = 300,
    int concurrent = 32, int concurrentPerAddress = 16, TimeProvider? clock = null) : BackgroundService
{
    public static CallbackIngress FromConfiguration(IConfiguration configuration)
    {
        int Limit(string name, int fallback, int max)
        {
            string key = "PROJECT333_LEVELPLAY_CALLBACK_" + name;
            var raw = configuration[key];
            if (string.IsNullOrWhiteSpace(raw)) return fallback;
            if (int.TryParse(raw, out var value) && value > 0 && value <= max) return value;
            throw new InvalidOperationException($"{key} must be an integer between 1 and {max}.");
        }
        return new CallbackIngress(
            Limit("PER_MINUTE", 1200, 100000),
            Limit("PER_IP_PER_MINUTE", 300, 100000),
            Limit("CONCURRENT", 32, 1024),
            Limit("CONCURRENT_PER_IP", 16, 1024));
    }

    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private readonly IngressGate _gate = new(concurrent, concurrentPerAddress);
    private readonly Dictionary<IPAddress, int> _requests = new();
    private readonly Dictionary<string, long> _counts = new(StringComparer.Ordinal);
    private long _start = (clock ?? TimeProvider.System).GetTimestamp();
    private int _total;

    public IDisposable? TryEnter(HttpContext context)
    {
        var ip = IngressGate.Address(context);
        lock (_requests)
        {
            if (_clock.GetElapsedTime(_start) >= TimeSpan.FromMinutes(1))
            {
                _start = _clock.GetTimestamp();
                _total = 0;
                _requests.Clear();
            }
            var used = _requests.GetValueOrDefault(ip);
            if (_total >= perMinute || used >= perAddress) return null;
            _requests[ip] = used + 1;
            _total++;
        }
        return _gate.TryEnter(context);
    }

    internal void Count(string code)
    {
        // All callers pass server-owned reason codes, never query parameters.
        lock (_counts) _counts[code] = _counts.GetValueOrDefault(code) + 1;
    }

    private void Flush()
    {
        string summary;
        lock (_counts)
        {
            if (_counts.Count == 0) return;
            summary = string.Join(" ", _counts.Select(pair => $"{pair.Key}={pair.Value}"));
            _counts.Clear();
        }
        Console.WriteLine($"[rewarded-ad] callback counts {summary}");
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1), _clock);
        try { while (await timer.WaitForNextTickAsync(stoppingToken)) Flush(); }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        finally { Flush(); }
    }
}
