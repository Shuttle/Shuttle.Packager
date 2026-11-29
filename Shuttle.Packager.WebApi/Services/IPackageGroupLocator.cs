namespace Shuttle.Packager.WebApi.Services;

public interface IPackageGroupLocator
{
    /// <summary>
    /// Finds the <c>packager.json</c> (if any) that applies to each project and returns a <see cref="PackageGroup" /> for every
    /// lock-step configuration found. Projects not in a lock-step group remain individually versioned.
    /// </summary>
    Task<IEnumerable<PackageGroup>> LocateAsync(IEnumerable<Project> projects, CancellationToken cancellationToken = default);
}
