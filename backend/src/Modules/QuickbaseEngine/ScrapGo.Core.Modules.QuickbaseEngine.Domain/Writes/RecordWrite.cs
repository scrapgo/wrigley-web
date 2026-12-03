namespace ScrapGo.Core.Modules.QuickbaseEngine.Domain.Writes;

/// <summary>
/// One Quickbase write keyed by its client's <c>Idempotency-Key</c> within a scope
/// (e.g. <c>deal:17511</c>): claimed before the write, completed with the response
/// returned to the client. A repeated key returns that response instead of writing again.
/// </summary>
/// <remarks>Written through raw SQL (an atomic claim), read through EF.</remarks>
public class RecordWrite
{
    private RecordWrite()
    {
    }

    public int Id { get; private set; }

    public string Scope { get; private set; } = string.Empty;

    public string IdempotencyKey { get; private set; } = string.Empty;

    public RecordWriteStatus Status { get; private set; }

    /// <summary>The response returned for the write; null while pending.</summary>
    public string? ResponseJson { get; private set; }

    /// <summary>When the key was claimed (the start of its retention).</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? CompletedAt { get; private set; }
}

public enum RecordWriteStatus
{
    Pending,
    Completed,
}
