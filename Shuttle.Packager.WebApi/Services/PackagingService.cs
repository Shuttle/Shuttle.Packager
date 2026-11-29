using System.Text;
using Shuttle.Contract;

namespace Shuttle.Packager.WebApi.Services;

public class PackagingService(ICommandRunner commandRunner) : IPackagingService
{
    private const string PushConfiguration = "Release";

    public async Task<CommandResult> BuildAsync(Project project, string configuration, CancellationToken cancellationToken = default)
    {
        return await commandRunner.ExecuteAsync($"build \"{Guard.AgainstNull(project).FilePath}\" --configuration {Guard.AgainstEmpty(configuration)}", cancellationToken);
    }

    public async Task<CommandResult> PackAsync(Project project, string configuration, CancellationToken cancellationToken = default)
    {
        return await commandRunner.ExecuteAsync($"pack \"{Guard.AgainstNull(project).FilePath}\" --configuration {Guard.AgainstEmpty(configuration)}", cancellationToken);
    }

    public async Task<CommandResult> PushAsync(Project project, PackageSourceOptions? packageSource, CancellationToken cancellationToken = default)
    {
        return await PushAsync(project, packageSource, false, cancellationToken);
    }

    public async Task<CommandResult> BuildAsync(PackageGroup packageGroup, string configuration, CancellationToken cancellationToken = default)
    {
        Guard.AgainstNull(packageGroup);
        Guard.AgainstEmpty(configuration);

        var solutionPath = packageGroup.GetSolutionPath();

        if (!string.IsNullOrEmpty(solutionPath))
        {
            return await commandRunner.ExecuteAsync($"build \"{solutionPath}\" --configuration {configuration}", cancellationToken);
        }

        return await ForEachAsync(packageGroup, project => BuildAsync(project, configuration, cancellationToken), cancellationToken);
    }

    public async Task<CommandResult> PackAsync(PackageGroup packageGroup, string configuration, CancellationToken cancellationToken = default)
    {
        Guard.AgainstEmpty(configuration);

        return await ForEachAsync(Guard.AgainstNull(packageGroup), project => PackAsync(project, configuration, cancellationToken), cancellationToken);
    }

    public async Task<CommandResult> PushAsync(PackageGroup packageGroup, PackageSourceOptions? packageSource, CancellationToken cancellationToken = default)
    {
        // `--skip-duplicate` lets a partially completed lock-step release be re-run without failing on the packages already pushed.
        return await ForEachAsync(Guard.AgainstNull(packageGroup), project => PushAsync(project, packageSource, true, cancellationToken), cancellationToken);
    }

    private async Task<CommandResult> PushAsync(Project project, PackageSourceOptions? packageSource, bool skipDuplicate, CancellationToken cancellationToken)
    {
        Guard.AgainstNull(project);

        var pack = await PackAsync(project, PushConfiguration, cancellationToken);

        if (pack.Failed)
        {
            return pack;
        }

        var command = $"nuget push \"{project.GetPackageFilePath(PushConfiguration)}\"";

        if (!string.IsNullOrWhiteSpace(packageSource?.Name))
        {
            command += $" -s {packageSource.Name}";
        }

        if (!string.IsNullOrWhiteSpace(packageSource?.Key))
        {
            command += $" -k {packageSource.Key}";
        }

        if (skipDuplicate)
        {
            command += " --skip-duplicate";
        }

        var push = await commandRunner.ExecuteAsync(command, cancellationToken);

        return new(pack.Log + "\n" + push.Log, push.Failed);
    }

    private static async Task<CommandResult> ForEachAsync(PackageGroup packageGroup, Func<Project, Task<CommandResult>> action, CancellationToken cancellationToken)
    {
        var log = new StringBuilder();
        var tiers = packageGroup.GetReleaseTiers();

        for (var index = 0; index < tiers.Count; index++)
        {
            log.AppendLine($"=== Tier {index + 1} of {tiers.Count}: {string.Join(", ", tiers[index].Select(item => item.Name))}");

            foreach (var project in tiers[index])
            {
                cancellationToken.ThrowIfCancellationRequested();

                log.AppendLine($"--- {project.Name} {project.Version}");

                var result = await action(project);

                log.AppendLine(result.Log);

                if (result.Failed)
                {
                    log.AppendLine($"!!! '{project.Name}' failed; remaining projects were not processed.");

                    return new(log.ToString(), true);
                }
            }
        }

        return new(log.ToString(), false);
    }
}
