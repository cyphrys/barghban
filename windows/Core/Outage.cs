namespace BarghBan.Core;

public enum OutageSource { Bale, Manual, Test }

public sealed record Outage
{
    public required DateTimeOffset Start { get; init; }
    public required DateTimeOffset End { get; init; }
    public OutageSource Source { get; init; }
    public string Subscriber { get; init; } = "";
    public string Bill { get; init; } = "";
    public string Reason { get; init; } = "";
    /// User chose to ignore this outage completely.
    public bool Skipped { get; init; }
    /// Alerts continue but this PC stays on.
    public bool KeepOn { get; init; }
    public string Id => Start.ToUniversalTime().ToString("yyyyMMddHHmm");
    public bool Overlaps(Outage o) => Start < o.End && o.Start < End;
}
