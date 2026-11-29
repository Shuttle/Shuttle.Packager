using System.Security.Cryptography;
using System.Text;

namespace Shuttle.Packager.WebApi;

public static class StableId
{
    /// <summary>
    /// Returns an identifier derived from the given path so that the same project or package group keeps its
    /// identifier across reloads.
    /// </summary>
    public static Guid For(string path)
    {
        var normalized = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).ToUpperInvariant();

        return new(MD5.HashData(Encoding.UTF8.GetBytes(normalized)));
    }
}
