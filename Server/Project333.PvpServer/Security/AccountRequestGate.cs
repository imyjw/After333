using System.Threading.RateLimiting;

namespace Project333.PvpServer.Security;

internal sealed class AccountLimitExceeded(int seconds) : Exception("Account request limit reached.")
{
    public int RetryAfterSeconds { get; } = seconds;
}

// Use the verified DB identity across IP and token changes. Idle partitions expire automatically.
public sealed class AccountRequestGate : IDisposable
{
    private readonly IHttpContextAccessor _accessor;
    private readonly Project333RateLimitSettings _settings;
    private readonly PartitionedRateLimiter<(Guid Account, bool Refresh)> _limiter;

    public AccountRequestGate(IHttpContextAccessor accessor, Project333RateLimitSettings settings)
    {
        _accessor = accessor;
        _settings = settings;
        _limiter = PartitionedRateLimiter.Create<(Guid Account, bool Refresh), (Guid Account, bool Refresh)>(
            key => RateLimitPartition.GetFixedWindowLimiter(key, partition => new FixedWindowRateLimiterOptions
            {
                PermitLimit = partition.Refresh ? settings.AuthPermitLimit : settings.AccountApiPermitLimit,
                Window = TimeSpan.FromSeconds(settings.WindowSeconds),
                QueueLimit = 0
            }));
    }

    public void Check(Guid account, bool refresh = false)
    {
        var context = _accessor.HttpContext;
        if (!_settings.Enabled || context == null || context.Response.HasStarted ||
            context.Items.ContainsKey(this)) return;

        using var lease = _limiter.AttemptAcquire((account, refresh));
        if (!lease.IsAcquired)
            throw new AccountLimitExceeded(Project333RateLimiting.RetryAfter(lease, _settings));
        context.Items[this] = true;
    }

    public void Dispose() => _limiter.Dispose();
}
