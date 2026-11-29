namespace Shuttle.Packager.WebApi.Repositories;

public interface IPackageGroupRepository
{
    Task<IEnumerable<PackageGroup>> GetAsync(CancellationToken cancellationToken = default);
    Task<PackageGroup> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task SaveAsync(IEnumerable<PackageGroup> packageGroups, CancellationToken cancellationToken = default);
}
