namespace PreciseOptimizer;

internal sealed class TweakDefinition
{
    public required string Id { get; init; }
    public required string Label { get; init; }
    public required string Description { get; init; }
    public required string Category { get; init; }
    public bool RequiresAdmin { get; init; }
    public bool DefaultOn { get; init; }
    public required Func<TweakResult> Apply { get; init; }
}

internal readonly record struct TweakResult(string Name, bool Ok, string Message);

internal sealed class SystemInfo
{
    public string OsName { get; set; } = "Windows";
    public string Cpu { get; set; } = "Unknown";
    public string Gpu { get; set; } = "Unknown";
    public double RamGb { get; set; }
    public string PowerPlan { get; set; } = "Unknown";
    public bool? GameMode { get; set; }
    public bool? GameDvr { get; set; }
    public bool? Hags { get; set; }
    public bool IsAdmin { get; set; }
}
