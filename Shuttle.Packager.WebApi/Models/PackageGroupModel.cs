namespace Shuttle.Packager.WebApi;

public class PackageGroupModel
{
    public class Member
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string Folder { get; set; } = string.Empty;
        public int Tier { get; set; }
        public List<ProjectModel.PackageReference> PackageReferences { get; set; } = [];
    }

    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Folder { get; set; } = string.Empty;
    public string VersioningMode { get; set; } = string.Empty;

    /// <summary>
    /// The shared version; empty when the members' versions differ (see <see cref="Versions" />).
    /// </summary>
    public string Version { get; set; } = string.Empty;

    public List<string> Versions { get; set; } = [];
    public List<Member> Projects { get; set; } = [];
}
