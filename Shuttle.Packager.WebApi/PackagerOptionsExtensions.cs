namespace Shuttle.Packager.WebApi;

public static class PackagerOptionsExtensions
{
    /// <summary>
    /// Resolves an optional package source name: an empty name resolves to <c>null</c> (the default source); an unknown name fails.
    /// </summary>
    public static bool TryGetPackageSource(this PackagerOptions options, string? name, out PackageSourceOptions? packageSource)
    {
        packageSource = null;

        if (string.IsNullOrWhiteSpace(name))
        {
            return true;
        }

        packageSource = options.PackageSources.FirstOrDefault(item => item.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

        return packageSource != null;
    }
}
