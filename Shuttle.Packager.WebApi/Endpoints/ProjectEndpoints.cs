using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using NuGet.Common;
using NuGet.Protocol.Core.Types;
using Shuttle.Packager.WebApi.Repositories;
using Shuttle.Packager.WebApi.Services;

namespace Shuttle.Packager.WebApi.Endpoints;

public static class ProjectEndpoints
{
    internal static ProjectModel.PackageReference Map(Project.PackageReference item)
    {
        return new()
        {
            Name = item.Name,
            Version = item.Version
        };
    }

    private static ProjectModel Map(Project project, ISet<string> sharedVersionFilePaths)
    {
        return new()
        {
            Id = project.Id,
            Name = project.Name,
            FilePath = project.FilePath,
            Folder = project.Folder,
            Version = project.Version,
            VersionFilePath = project.VersionFilePath,
            PackageGroupId = project.PackageGroupId,
            SharesVersionFile = sharedVersionFilePaths.Contains(project.VersionFilePath),
            PackageReferences = project.PackageReferences.Select(Map).ToList()
        };
    }

    internal static IResult Result(CommandResult result)
    {
        return Results.Ok(new
        {
            result.Log,
            result.Failed
        });
    }

    public static WebApplication MapProjectEndpoints(this WebApplication app)
    {
        app.MapGet("/projects", async (IProjectRepository repository) =>
        {
            var projects = (await repository.GetAsync()).ToList();

            // a version file (e.g. `Directory.Build.props`) declaring the version of more than one project cannot be changed for a single project
            var sharedVersionFilePaths = projects
                .Where(project => !string.IsNullOrEmpty(project.VersionFilePath))
                .GroupBy(project => project.VersionFilePath, StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            return projects.Select(project => Map(project, sharedVersionFilePaths));
        });

        app.MapPatch("/projects/load", async (IOptions<PackagerOptions> options, IProjectRepository projectRepository, IPackageGroupRepository packageGroupRepository, IPackageGroupLocator packageGroupLocator, CancellationToken cancellationToken) =>
        {
            var baseFolder = options.Value.BaseFolder;
            var folderIgnoreExpression = options.Value.FolderIgnoreExpression;

            var projects = Directory.EnumerateFiles(baseFolder, "*.csproj", SearchOption.AllDirectories)
                .Where(file => !Regex.IsMatch(Path.GetDirectoryName(file)!, folderIgnoreExpression, RegexOptions.IgnoreCase))
                .Select(file => new Project(file))
                .ToList();

            IEnumerable<PackageGroup> packageGroups;

            try
            {
                packageGroups = await packageGroupLocator.LocateAsync(projects, cancellationToken);
            }
            catch (ApplicationException ex)
            {
                return Results.Problem(detail: ex.Message, title: "Could not determine the package groups.", statusCode: 500);
            }

            await projectRepository.SaveAsync(projects);
            await packageGroupRepository.SaveAsync(packageGroups, cancellationToken);

            return Results.Ok("Projects refreshed and saved successfully.");
        });

        app.MapPatch("/projects/{id:guid}/build", async (IProjectRepository repository, IPackagingService packagingService, Guid id, PackageOptionsModel model, CancellationToken cancellationToken) =>
        {
            return Result(await packagingService.BuildAsync(await repository.GetAsync(id), model.Configuration, cancellationToken));
        });

        app.MapPatch("/projects/{id:guid}/pack", async (IProjectRepository repository, IPackagingService packagingService, Guid id, PackageOptionsModel model, CancellationToken cancellationToken) =>
        {
            return Result(await packagingService.PackAsync(await repository.GetAsync(id), model.Configuration, cancellationToken));
        });

        app.MapPatch("/projects/{id:guid}/push", async (IOptions<PackagerOptions> options, IProjectRepository repository, IPackagingService packagingService, Guid id, PackageOptionsModel model, CancellationToken cancellationToken) =>
        {
            if (!options.Value.TryGetPackageSource(model.PackageSourceName, out var packageSource))
            {
                return Results.BadRequest($"Unknown package source name '{model.PackageSourceName}'.");
            }

            return Result(await packagingService.PushAsync(await repository.GetAsync(id), packageSource, cancellationToken));
        });

        app.MapPatch("/projects/{id:guid}/property", async (IProjectRepository repository, Guid id, PropertyPatchModel model, CancellationToken cancellationToken) =>
        {
            var project = await repository.GetAsync(id);

            switch (model.Name.ToUpperInvariant())
            {
                case "VERSION":
                {
                    if (!string.IsNullOrWhiteSpace(model.Value) && await project.SetVersionAsync(model.Value, cancellationToken))
                    {
                        return Results.Ok();
                    }

                    break;
                }
            }

            return Results.BadRequest();
        });

        app.MapPatch("/projects/{id:guid}/open", async (IOptions<PackagerOptions> options, IProjectRepository repository, Guid id) =>
        {
            var project = await repository.GetAsync(id);

            return Open(options.Value, project.GetSolutionPath(), project.Name);
        });

        app.MapGet("/projects/{id:guid}/package-version", async (IOptions<PackagerOptions> options, IProjectRepository repository, IPackageVersionService packageVersionService, Guid id, string? packageSourceName, CancellationToken cancellationToken) =>
        {
            if (!options.Value.TryGetPackageSource(packageSourceName, out var packageSourceOptions))
            {
                return Results.BadRequest($"Unknown package source name '{packageSourceName}'.");
            }

            var project = await repository.GetAsync(id);

            try
            {
                return Results.Ok(new
                {
                    Version = await packageVersionService.GetLatestVersionAsync(project.Name, packageSourceOptions, cancellationToken)
                });
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (ApplicationException ex)
            {
                return Results.BadRequest(ex.Message);
            }
            catch (FatalProtocolException ex)
            {
                return Results.Problem(detail: ExceptionUtilities.DisplayMessage(ex), title: $"Could not reach package source '{packageSourceName ?? "nuget.org"}'.", statusCode: 502);
            }
            catch (Exception ex)
            {
                return Results.Problem(detail: ExceptionUtilities.DisplayMessage(ex), title: $"Could not determine the latest version for '{project.Name}'.", statusCode: 500);
            }
        });

        return app;
    }

    internal static IResult Open(PackagerOptions options, string solutionPath, string name)
    {
        if (string.IsNullOrEmpty(solutionPath))
        {
            return Results.Problem(new()
            {
                Detail = $"Cannot find a solution path for '{name}'."
            });
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = options.VisualStudioPath,
            Arguments = $"\"{solutionPath}\""
        });

        return Results.Ok();
    }
}
