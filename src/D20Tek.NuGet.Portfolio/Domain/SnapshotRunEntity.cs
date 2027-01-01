using System.Diagnostics.CodeAnalysis;

namespace D20Tek.NuGet.Portfolio.Domain;

public sealed class SnapshotRunEntity : IEntity
{
    public const int ScopeMaxLength = 64;

    public int Id { get; private set; }

    public DateTime StartedAt { get; private set; }

    public string Scope { get; private set; } = string.Empty;

    public int Saved { get; private set; }

    public int Failed { get; private set; }

    public int VersionsChanged { get; private set; }

    public string? Errors { get; private set; }

    public DateTime? DataAsOf { get; private set; }

    public bool IsStale { get; private set; }

    [ExcludeFromCodeCoverage]
    private SnapshotRunEntity() { }

    private SnapshotRunEntity(
        DateTime startedAt,
        string scope,
        int saved,
        int failed,
        int versionsChanged,
        string? errors,
        DateTime? dataAsOf,
        bool isStale)
    {
        StartedAt = startedAt;
        Scope = scope;
        Saved = saved;
        Failed = failed;
        VersionsChanged = versionsChanged;
        Errors = errors;
        DataAsOf = dataAsOf;
        IsStale = isStale;
    }

    public static SnapshotRunEntity Create(
        DateTime startedAt,
        string scope,
        int saved,
        int failed,
        int versionsChanged,
        IEnumerable<string> errors,
        DateTime? dataAsOf = null,
        bool isStale = false) =>
        new(startedAt,
            scope,
            saved,
            failed,
            versionsChanged,
            errors.Any() ? string.Join(Environment.NewLine, errors) : null,
            dataAsOf,
            isStale);
}
