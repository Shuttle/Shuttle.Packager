namespace Shuttle.Packager.WebApi.Services;

public interface IPackagingService
{
    Task<CommandResult> BuildAsync(Project project, string configuration, CancellationToken cancellationToken = default);
    Task<CommandResult> PackAsync(Project project, string configuration, CancellationToken cancellationToken = default);

    /// <summary>
    /// Packs the project (Release) and pushes the resulting package to the given package source, or the default source when none is given.
    /// </summary>
    Task<CommandResult> PushAsync(Project project, PackageSourceOptions? packageSource, CancellationToken cancellationToken = default);

    Task<CommandResult> BuildAsync(PackageGroup packageGroup, string configuration, CancellationToken cancellationToken = default);

    /// <summary>
    /// Packs every project in the group, tier by tier (see <see cref="PackageGroup.GetReleaseTiers" />), stopping at the first failure.
    /// </summary>
    Task<CommandResult> PackAsync(PackageGroup packageGroup, string configuration, CancellationToken cancellationToken = default);

    /// <summary>
    /// Packs and pushes every project in the group, tier by tier, stopping at the first failure.
    /// </summary>
    Task<CommandResult> PushAsync(PackageGroup packageGroup, PackageSourceOptions? packageSource, CancellationToken cancellationToken = default);
}
