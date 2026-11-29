using Microsoft.Extensions.Options;
using NuGet.Common;
using NuGet.Protocol.Core.Types;
using Shuttle.Packager.WebApi.Repositories;
using Shuttle.Packager.WebApi.Services;

namespace Shuttle.Packager.WebApi.Endpoints;

public static class PackageGroupEndpoints
{
    private record PackageVersionModel(string Name, string Version);

    private static PackageGroupModel Map(PackageGroup packageGroup)
    {
        var tiers = packageGroup.GetReleaseTiers();

        return new()
        {
            Id = packageGroup.Id,
            Name = packageGroup.Name,
            Folder = packageGroup.Folder,
            VersioningMode = packageGroup.Configuration.VersioningMode.ToString(),
            Version = packageGroup.Version,
            Versions = packageGroup.Versions.ToList(),
            Projects = tiers
                .SelectMany((tier, index) => tier.Select(project => new PackageGroupModel.Member
                {
                    Id = project.Id,
                    Name = project.Name,
                    Version = project.Version,
                    Folder = project.Folder,
                    Tier = index + 1,
                    PackageReferences = project.PackageReferences.Select(ProjectEndpoints.Map).ToList()
                }))
                .ToList()
        };
    }

    public static WebApplication MapPackageGroupEndpoints(this WebApplication app)
    {
        app.MapGet("/package-groups", async (IPackageGroupRepository repository, CancellationToken cancellationToken) =>
        {
            try
            {
                return Results.Ok((await repository.GetAsync(cancellationToken)).Select(Map).ToList());
            }
            catch (ApplicationException ex)
            {
                return Results.Problem(detail: ex.Message, title: "Could not list the package groups.", statusCode: 500);
            }
        });

        app.MapPatch("/package-groups/{id:guid}/build", async (IPackageGroupRepository repository, IPackagingService packagingService, Guid id, PackageOptionsModel model, CancellationToken cancellationToken) =>
        {
            return ProjectEndpoints.Result(await packagingService.BuildAsync(await repository.GetAsync(id, cancellationToken), model.Configuration, cancellationToken));
        });

        app.MapPatch("/package-groups/{id:guid}/pack", async (IPackageGroupRepository repository, IPackagingService packagingService, Guid id, PackageOptionsModel model, CancellationToken cancellationToken) =>
        {
            return ProjectEndpoints.Result(await packagingService.PackAsync(await repository.GetAsync(id, cancellationToken), model.Configuration, cancellationToken));
        });

        app.MapPatch("/package-groups/{id:guid}/push", async (IOptions<PackagerOptions> options, IPackageGroupRepository repository, IPackagingService packagingService, Guid id, PackageOptionsModel model, CancellationToken cancellationToken) =>
        {
            if (!options.Value.TryGetPackageSource(model.PackageSourceName, out var packageSource))
            {
                return Results.BadRequest($"Unknown package source name '{model.PackageSourceName}'.");
            }

            var packageGroup = await repository.GetAsync(id, cancellationToken);

            if (string.IsNullOrEmpty(packageGroup.Version))
            {
                return Results.BadRequest($"Package group '{packageGroup.Name}' cannot be pushed while its projects have different versions ({string.Join(", ", packageGroup.Versions)}); set a single version first.");
            }

            return ProjectEndpoints.Result(await packagingService.PushAsync(packageGroup, packageSource, cancellationToken));
        });

        app.MapPatch("/package-groups/{id:guid}/property", async (IPackageGroupRepository repository, Guid id, PropertyPatchModel model, CancellationToken cancellationToken) =>
        {
            var packageGroup = await repository.GetAsync(id, cancellationToken);

            switch (model.Name.ToUpperInvariant())
            {
                case "VERSION":
                {
                    if (string.IsNullOrWhiteSpace(model.Value))
                    {
                        return Results.BadRequest("A version is required.");
                    }

                    try
                    {
                        await packageGroup.SetVersionAsync(model.Value, cancellationToken);
                    }
                    catch (ApplicationException ex)
                    {
                        return Results.BadRequest(ex.Message);
                    }

                    return Results.Ok();
                }
            }

            return Results.BadRequest();
        });

        app.MapPatch("/package-groups/{id:guid}/open", async (IOptions<PackagerOptions> options, IPackageGroupRepository repository, Guid id, CancellationToken cancellationToken) =>
        {
            var packageGroup = await repository.GetAsync(id, cancellationToken);

            return ProjectEndpoints.Open(options.Value, packageGroup.GetSolutionPath(), packageGroup.Name);
        });

        app.MapGet("/package-groups/{id:guid}/package-version", async (IOptions<PackagerOptions> options, IPackageGroupRepository repository, IPackageVersionService packageVersionService, Guid id, string? packageSourceName, CancellationToken cancellationToken) =>
        {
            if (!options.Value.TryGetPackageSource(packageSourceName, out var packageSourceOptions))
            {
                return Results.BadRequest($"Unknown package source name '{packageSourceName}'.");
            }

            var packageGroup = await repository.GetAsync(id, cancellationToken);
            var versions = new List<PackageVersionModel>();

            foreach (var project in packageGroup.Projects)
            {
                string version;

                try
                {
                    version = await packageVersionService.GetLatestVersionAsync(project.Name, packageSourceOptions, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (ApplicationException)
                {
                    // the package has not been published to this source yet
                    version = string.Empty;
                }
                catch (FatalProtocolException ex)
                {
                    return Results.Problem(detail: ExceptionUtilities.DisplayMessage(ex), title: $"Could not reach package source '{packageSourceName ?? "nuget.org"}'.", statusCode: 502);
                }

                versions.Add(new(project.Name, version));
            }

            var distinct = versions
                .Select(item => item.Version)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            return Results.Ok(new
            {
                Version = distinct.Count == 1 ? distinct[0] : string.Join(" | ", distinct.Where(item => !string.IsNullOrEmpty(item))),
                Projects = versions
            });
        });

        return app;
    }
}
