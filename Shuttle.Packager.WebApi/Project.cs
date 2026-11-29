using System.Text.RegularExpressions;
using Shuttle.Contract;

namespace Shuttle.Packager.WebApi;

public class Project
{
    public class PackageReference(string name, string version)
    {
        public string Name { get; init; } = Guard.AgainstEmpty(name);
        public string Version { get; init; } = Guard.AgainstEmpty(version);
    }

    private const string DirectoryBuildPropsFileName = "Directory.Build.props";

    private static readonly Regex VersionExpression = new("<Version>(?<version>[^<\\r\\n]*)</Version>", RegexOptions.Compiled);
    private static readonly Regex PackageReferenceExpression = new("<PackageReference\\s+Include=\"(?<name>.*?)\"\\s+Version=\"(?<version>.*?)\".*?>", RegexOptions.Compiled);

    private string _solutionPath = string.Empty;

    public Project(string path)
    {
        if (!File.Exists(path))
        {
            throw new ArgumentException($"Project file '{path}' could not be found.");
        }

        FilePath = Guard.AgainstEmpty(path);
        Folder = Path.GetDirectoryName(path) ?? string.Empty;
        Name = Path.GetFileNameWithoutExtension(path);
        Id = StableId.For(path);

        Read();
    }

    public Guid Id { get; }
    public string FilePath { get; }
    public string Folder { get; }
    public string Name { get; }
    public string Version { get; private set; } = string.Empty;

    /// <summary>
    /// The file that declares the <c>&lt;Version&gt;</c> for this project: the project file itself or, when the project file
    /// does not declare one, the nearest <c>Directory.Build.props</c> within the same repository that does.
    /// </summary>
    public string VersionFilePath { get; private set; } = string.Empty;

    public Guid? PackageGroupId { get; private set; }
    public List<PackageReference> PackageReferences { get; private set; } = [];

    private void Read()
    {
        var contents = File.ReadAllText(FilePath);

        var match = VersionExpression.Match(contents);

        if (match.Success)
        {
            Version = match.Groups["version"].Value;
            VersionFilePath = FilePath;
        }
        else
        {
            ReadInheritedVersion();
        }

        PackageReferences = PackageReferenceExpression
            .Matches(contents)
            .Select(m => new PackageReference(m.Groups["name"].Value, m.Groups["version"].Value))
            .ToList();
    }

    private void ReadInheritedVersion()
    {
        var folder = Folder;

        while (!string.IsNullOrEmpty(folder))
        {
            var propsPath = Path.Combine(folder, DirectoryBuildPropsFileName);

            if (File.Exists(propsPath))
            {
                var match = VersionExpression.Match(File.ReadAllText(propsPath));

                if (match.Success)
                {
                    Version = match.Groups["version"].Value;
                    VersionFilePath = propsPath;
                    return;
                }
            }

            if (IsRepositoryRoot(folder))
            {
                return;
            }

            folder = Path.GetDirectoryName(folder);
        }
    }

    internal static bool IsRepositoryRoot(string folder)
    {
        var git = Path.Combine(folder, ".git");

        return Directory.Exists(git) || File.Exists(git);
    }

    public void AssignPackageGroup(Guid packageGroupId)
    {
        PackageGroupId = packageGroupId;
    }

    public bool References(Project project)
    {
        return PackageReferences.Any(item => item.Name.Equals(project.Name, StringComparison.OrdinalIgnoreCase));
    }

    public string GetSolutionPath()
    {
        var path = Path.GetDirectoryName(FilePath);

        while (string.IsNullOrEmpty(_solutionPath))
        {
            if (path == null)
            {
                return string.Empty;
            }

            _solutionPath = FindSolution(path);

            path = Path.GetDirectoryName(path);
        }

        return _solutionPath;
    }

    internal static string FindSolution(string folder)
    {
        return Directory.GetFiles(folder, "*.slnx").FirstOrDefault() ?? Directory.GetFiles(folder, "*.sln").FirstOrDefault() ?? string.Empty;
    }

    public async Task<bool> SetVersionAsync(string version, CancellationToken cancellationToken = default)
    {
        Guard.AgainstEmpty(version);

        if (string.IsNullOrEmpty(VersionFilePath))
        {
            return false;
        }

        if (!await WriteVersionAsync(VersionFilePath, version, cancellationToken))
        {
            return false;
        }

        Version = version;

        return true;
    }

    internal static async Task<bool> WriteVersionAsync(string path, string version, CancellationToken cancellationToken)
    {
        string contents;
        System.Text.Encoding encoding;

        // The detected encoding is kept so that a byte order mark (BOM) present in the original file is preserved.
        using (var reader = new StreamReader(path, detectEncodingFromByteOrderMarks: true))
        {
            contents = await reader.ReadToEndAsync(cancellationToken);
            encoding = reader.CurrentEncoding;
        }

        var hasPreamble = (await File.ReadAllBytesAsync(path, cancellationToken)).AsSpan().StartsWith(encoding.GetPreamble());

        if (!hasPreamble && encoding is System.Text.UTF8Encoding)
        {
            encoding = new System.Text.UTF8Encoding(false);
        }

        var match = VersionExpression.Match(contents);

        if (!match.Success)
        {
            return false;
        }

        var updatedContents = string.Concat(contents.AsSpan(0, match.Index), $"<Version>{version}</Version>", contents.AsSpan(match.Index + match.Length));

        await File.WriteAllTextAsync(path, updatedContents, encoding, cancellationToken);

        return true;
    }

    internal void ApplyVersion(string version)
    {
        Version = version;
    }

    public string GetPackageFilePath(string configuration)
    {
        var path = Path.Combine(Guard.AgainstEmpty(Path.GetDirectoryName(FilePath)), "bin", Guard.AgainstEmpty(configuration), $"{Name}.{Version}.nupkg");

        return !File.Exists(path) ? throw new ApplicationException($"Could not find package file '{path}'.") : path;
    }
}
