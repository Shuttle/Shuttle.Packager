namespace Shuttle.Packager.WebApi.Repositories;

public class InMemoryPackageGroupRepository : IPackageGroupRepository
{
    private readonly Lock _lock = new();
    private Dictionary<Guid, PackageGroup> _packageGroups = new();

    public Task<IEnumerable<PackageGroup>> GetAsync(CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            return Task.FromResult<IEnumerable<PackageGroup>>(_packageGroups.Values.ToList());
        }
    }

    public Task<PackageGroup> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            return _packageGroups.TryGetValue(id, out var packageGroup)
                ? Task.FromResult(packageGroup)
                : throw new ApplicationException($"Could not find package group with id '{id}'.");
        }
    }

    public Task SaveAsync(IEnumerable<PackageGroup> packageGroups, CancellationToken cancellationToken = default)
    {
        var replacement = packageGroups.ToDictionary(item => item.Id);

        lock (_lock)
        {
            _packageGroups = replacement;
        }

        return Task.CompletedTask;
    }
}
