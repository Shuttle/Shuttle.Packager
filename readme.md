# Shuttle.Packager

Provides a Web API and a Vue front-end for managing NuGet packages.

The structure for the settings is as follows:

```json
  "Packager": {
    "BaseFolder": "<search for .csproj file from here, recursively>",
    "VisualStudioPath": "<path to visual studio C:\\Program Files\\Microsoft Visual Studio\\2022\\Community\\Common7\\IDE\\devenv.exe>",
    "PackageSources": [
      {
        "Name": "my-packages",
        "Key": "key",
        "Url": "https://my-feed.example.com/v3/index.json"
      },
      {
        "Name": "local",
        "Url": "D:\\packages\\local-feed"
      }
    ]
  }
```

`Url` identifies where a package source's packages actually live and is used to look up the latest published
version of a project (via the "get package version" action) — it accepts either a NuGet V3 service index URL
(e.g. `https://api.nuget.org/v3/index.json`) or a local folder path used as a NuGet feed (e.g. one added with
`dotnet nuget add source <folder>` for locally-built development packages). When the version check is run
without selecting a package source, it defaults to nuget.org. `Key` is only required for sources you push to.

## Versioning mode (`packager.json`)

By default every project is versioned individually. A repository can instead opt into **lock-step** versioning,
where all of its packages share one version and are released together, by adding a `packager.json` file to its root:

```json
{
  "versioningMode": "LockStep",
  "tagFormat": "v{version}",
  "exclude": [
    "**/*.Tests.csproj"
  ]
}
```

| Setting | Default | Description |
| --- | --- | --- |
| `versioningMode` | `Individual` | `Individual` or `LockStep`. |
| `tagFormat` | `v{version}` | The git tag format for a release (reserved; tagging is not performed yet). |
| `exclude` | *(none)* | Glob patterns, relative to the folder containing `packager.json`, for projects that are not part of the lock-step group. |

The nearest `packager.json` is found by walking up from each project's folder, stopping at the repository root (the folder
containing `.git`). In `LockStep` mode:

- The repository is shown as a single row (named after its folder) with a `lock-step` chip; expanding the package list
  shows each member package and its release tier. Its packages are not listed individually.
- Only projects that declare a `<Version>` (in the project file or an inherited `Directory.Build.props`) and are not
  excluded become members.
- Setting the version updates every file that declares a member's `<Version>`. While the members have different versions
  they are shown in orange and pushing is refused until a single version is set.
- Pack and push process the members in **release tiers**: a package that references (via `PackageReference`) another member
  is placed in a later tier, so dependencies are pushed first. Processing stops at the first failure; pushes use
  `--skip-duplicate` so a partially completed release can be re-run.
- Clicking the `lock-step` chip switches the group to **individual** on the front-end, e.g. to release a fix to a single,
  non-core package (a transport) without bumping the whole group. The member packages are then listed individually (each
  with an `individual` chip; clicking it switches back) and can be versioned, packed and pushed on their own. The choice is
  remembered in the browser only; `packager.json` is not changed. A member whose `<Version>` is declared in a file shared
  with other packages (e.g. a common `Directory.Build.props`) cannot be versioned individually. Once a member's version
  differs, the group shows mixed versions and refuses a group push until the next group version is set.

When a project does not declare `<Version>` itself, the version is read from (and written to) the nearest
`Directory.Build.props` up to the repository root that does.