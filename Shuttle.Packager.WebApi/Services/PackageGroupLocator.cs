using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.FileSystemGlobbing;
using Shuttle.Contract;

namespace Shuttle.Packager.WebApi.Services;

public class PackageGroupLocator : IPackageGroupLocator
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<IEnumerable<PackageGroup>> LocateAsync(IEnumerable<Project> projects, CancellationToken cancellationToken = default)
    {
        var configurations = new Dictionary<string, (string Folder, PackagerConfiguration Configuration)?>(StringComparer.OrdinalIgnoreCase);
        var members = new Dictionary<string, List<Project>>(StringComparer.OrdinalIgnoreCase);

        foreach (var project in Guard.AgainstNull(projects))
        {
            var found = await FindAsync(project.Folder, configurations, cancellationToken);

            if (found == null || found.Value.Configuration.VersioningMode != VersioningMode.LockStep || string.IsNullOrEmpty(project.Version))
            {
                continue;
            }

            var (folder, configuration) = found.Value;

            if (IsExcluded(folder, configuration, project))
            {
                continue;
            }

            if (!members.TryGetValue(folder, out var list))
            {
                list = [];
                members.Add(folder, list);
            }

            list.Add(project);
        }

        return members
            .Select(pair => new PackageGroup(pair.Key, configurations[pair.Key]!.Value.Configuration, pair.Value))
            .ToList();
    }

    private static bool IsExcluded(string folder, PackagerConfiguration configuration, Project project)
    {
        if (configuration.Exclude.Count == 0)
        {
            return false;
        }

        var matcher = new Matcher(StringComparison.OrdinalIgnoreCase);

        matcher.AddInclude("**/*");
        matcher.AddExcludePatterns(configuration.Exclude);

        return !matcher.Match(folder, Path.GetRelativePath(folder, project.FilePath)).HasMatches;
    }

    private static async Task<(string Folder, PackagerConfiguration Configuration)?> FindAsync(string start, Dictionary<string, (string Folder, PackagerConfiguration Configuration)?> cache, CancellationToken cancellationToken)
    {
        var visited = new List<string>();
        var folder = start;
        (string Folder, PackagerConfiguration Configuration)? result = null;

        while (!string.IsNullOrEmpty(folder))
        {
            if (cache.TryGetValue(folder, out var cached))
            {
                result = cached;
                break;
            }

            visited.Add(folder);

            var path = Path.Combine(folder, PackagerConfiguration.FileName);

            if (File.Exists(path))
            {
                result = (folder, await ReadAsync(path, cancellationToken));
                break;
            }

            if (Project.IsRepositoryRoot(folder))
            {
                break;
            }

            folder = Path.GetDirectoryName(folder);
        }

        foreach (var item in visited)
        {
            cache[item] = result;
        }

        return result;
    }

    private static async Task<PackagerConfiguration> ReadAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = File.OpenRead(path);

            return await JsonSerializer.DeserializeAsync<PackagerConfiguration>(stream, SerializerOptions, cancellationToken) ?? new PackagerConfiguration();
        }
        catch (JsonException ex)
        {
            throw new ApplicationException($"Could not read '{path}': {ex.Message}", ex);
        }
    }
}
