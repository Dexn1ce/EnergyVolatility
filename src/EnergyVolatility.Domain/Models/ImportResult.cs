namespace EnergyVolatility.Domain.Models;

public sealed class ImportResult
{
    public string SourceFile { get; init; } = "";

    public int TotalRecords { get; set; }

    public int InsertedRecords { get; set; }

    public int UpdatedRecords { get; set; }

    public int SkippedRecords { get; set; }

    public int RejectedRecords { get; set; }

    public DateTime StartedAt { get; init; } = DateTime.UtcNow;

    public DateTime? CompletedAt { get; set; }

    public List<string> Errors { get; } = new();

    public TimeSpan? Duration =>
        CompletedAt - StartedAt;

    public bool IsSuccessful =>
        CompletedAt.HasValue && RejectedRecords == 0
        && Errors.Count == 0;

    public void Complete()
    {
        CompletedAt = DateTime.UtcNow;
    }
}
