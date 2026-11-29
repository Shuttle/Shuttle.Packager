using Shuttle.Contract;

namespace Shuttle.Packager.WebApi;

/// <summary>
/// The packable projects of a repository whose <c>packager.json</c> specifies <see cref="VersioningMode.LockStep" />.
/// All projects in the group share a single version and are packed/pushed together in dependency order.
/// </summary>
public class PackageGroup
{
    public PackageGroup(string folder, PackagerConfiguration configuration, IEnumerable<Project> projects)
    {
        Folder = Guard.AgainstEmpty(folder);
        Configuration = Guard.AgainstNull(configuration);
        Projects = Guard.AgainstNull(projects).OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToList();
        Id = StableId.For(folder);
        Name = Path.GetFileName(folder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));

        foreach (var project in Projects)
        {
            project.AssignPackageGroup(Id);
        }
    }

    public Guid Id { get; }
    public string Name { get; }
    public string Folder { get; }
    public PackagerConfiguration Configuration { get; }
    public IReadOnlyList<Project> Projects { get; }

    /// <summary>
    /// The shared version, or an empty string when the projects in the group do not (yet) have the same version.
    /// </summary>
    public string Version => Versions.Count == 1 ? Versions[0] : string.Empty;

    public IReadOnlyList<string> Versions => Projects
        .Select(item => item.Version)
        .Where(item => !string.IsNullOrEmpty(item))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToList();

    public string GetSolutionPath()
    {
        return Project.FindSolution(Folder);
    }

    /// <summary>
    /// Returns the projects in release order: each tier only references (via <c>PackageReference</c>) projects in earlier tiers,
    /// so a tier can only be packed once the packages in the preceding tiers have been published.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<Project>> GetReleaseTiers()
    {
        var remaining = Projects.ToList();
        var tiers = new List<IReadOnlyList<Project>>();

        while (remaining.Count > 0)
        {
            var tier = remaining
                .Where(project => remaining.All(other => other == project || !project.References(other)))
                .ToList();

            if (tier.Count == 0)
            {
                throw new ApplicationException($"The projects in package group '{Name}' have circular package references: {string.Join(", ", remaining.Select(item => item.Name))}.");
            }

            tiers.Add(tier);
            remaining.RemoveAll(tier.Contains);
        }

        return tiers;
    }

    public async Task SetVersionAsync(string version, CancellationToken cancellationToken = default)
    {
        Guard.AgainstEmpty(version);

        var unversioned = Projects.Where(item => string.IsNullOrEmpty(item.VersionFilePath)).Select(item => item.Name).ToList();

        if (unversioned.Count > 0)
        {
            throw new ApplicationException($"Cannot set the version for package group '{Name}' since these projects do not declare a <Version>: {string.Join(", ", unversioned)}.");
        }

        foreach (var path in Projects.Select(item => item.VersionFilePath).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!await Project.WriteVersionAsync(path, version, cancellationToken))
            {
                throw new ApplicationException($"Could not set the version in '{path}'.");
            }
        }

        foreach (var project in Projects)
        {
            project.ApplyVersion(version);
        }
    }
}
