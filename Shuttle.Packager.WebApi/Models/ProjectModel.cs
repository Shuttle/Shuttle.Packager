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
    /// Set when the project is versioned in lock-step as part of a package group.
    /// </summary>
    public Guid? PackageGroupId { get; set; }
}