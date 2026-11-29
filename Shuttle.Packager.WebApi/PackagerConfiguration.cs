namespace Shuttle.Packager.WebApi;

public enum VersioningMode
{
    Individual,
    LockStep
}

/// <summary>
/// The contents of a <c>packager.json</c> file placed at the root of a repository.
/// When no such file is found the projects in the repository are versioned individually.
/// </summary>
public class PackagerConfiguration
{
    public const string FileName = "packager.json";

    public VersioningMode VersioningMode { get; set; } = VersioningMode.Individual;
    public string TagFormat { get; set; } = "v{version}";
    public List<string> Exclude { get; set; } = [];
}
