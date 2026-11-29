namespace Shuttle.Packager.WebApi;

public class ProjectModel
{
    public class PackageReference
    {
        public string Name { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
    }

    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;

    public List<PackageReference> PackageReferences { get; set; } = [];
    public string FilePath { get; set; } = string.Empty;
    public string Folder { get; set; } = string.Empty;

    /// <summary>
    /// The file that declares the project's version: the project file itself or an inherited <c>Directory.Build.props</c>.
    /// </summary>
    public string VersionFilePath { get; set; } = string.Empty;

    /// <summary>
    /// Set when the project is versioned in lock-step as part of a package group.
    /// </summary>
    public Guid? PackageGroupId { get; set; }

    /// <summary>
    /// Set when the file declaring the project's version (e.g. an inherited <c>Directory.Build.props</c>) also declares the
    /// version of other projects, so that the version cannot be changed for this project alone.
    /// </summary>
    public bool SharesVersionFile { get; set; }
}