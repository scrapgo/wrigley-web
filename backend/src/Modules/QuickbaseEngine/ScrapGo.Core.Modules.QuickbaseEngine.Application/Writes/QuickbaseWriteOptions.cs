using System.ComponentModel.DataAnnotations;

namespace ScrapGo.Core.Modules.QuickbaseEngine.Application.Writes;

/// <summary>
/// Retry and idempotency settings for Quickbase writes, bound from <c>Quickbase:Write</c>
/// (<c>Quickbase__Write__MaxAttempts</c>, …). No secrets, safe defaults.
/// </summary>
public sealed class QuickbaseWriteOptions
{
    public const string SectionName = "Quickbase:Write";

    /// <summary>Attempts in all, the first included (429s, and 5xx/timeouts the duplicate check cleared).</summary>
    [Range(1, 5)]
    public int MaxAttempts { get; set; } = 3;

    /// <summary>First retry delay; later ones double, with jitter.</summary>
    [Range(typeof(TimeSpan), "00:00:00.001", "00:01:00")]
    public TimeSpan RetryBaseDelay { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>The longest a <c>Retry-After</c> is honored; a longer one fails the write instead.</summary>
    [Range(typeof(TimeSpan), "00:00:00.001", "00:05:00")]
    public TimeSpan MaxRetryAfter { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>Timeout of each write attempt.</summary>
    [Range(typeof(TimeSpan), "00:00:01", "00:05:00")]
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(15);

    /// <summary>How long an <c>Idempotency-Key</c> keeps returning its first response.</summary>
    [Range(typeof(TimeSpan), "00:01:00", "7.00:00:00")]
    public TimeSpan IdempotencyRetention { get; set; } = TimeSpan.FromHours(24);

    /// <summary>After this, a claim that was never completed (the process died mid-write) can be taken over.</summary>
    [Range(typeof(TimeSpan), "00:00:30", "01:00:00")]
    public TimeSpan IdempotencyClaimTimeout { get; set; } = TimeSpan.FromMinutes(5);
}
