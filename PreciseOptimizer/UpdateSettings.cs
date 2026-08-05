namespace PreciseOptimizer;

internal static class UpdateSettings
{
    /// <summary>GitHub owner/repo that publishes PreciseOptimizer-Setup.exe on Releases.</summary>
    public const string GitHubRepo = "bangledooshbreg-collab/PreciseOptimizer";

    /// <summary>Optional hosted manifest (overrides GitHub when set). Example: https://precise.lol/optimizer/update.json</summary>
    public const string? ManifestUrl = null;

    public const string SetupAssetName = "PreciseOptimizer-Setup.exe";

    public const string ProductName = "Precise Optimizer";
}
