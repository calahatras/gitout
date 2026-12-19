using System;
using System.IO;
using System.Linq;

namespace GitOut.Features.IO;

public class DirectoryPath
{
    private DirectoryPath(string directory)
    {
        char[] invalidCharacters = Path.GetInvalidPathChars();
        if (directory.Any(invalidCharacters.Contains))
        {
            throw new ArgumentException("Path contains invalid characters", nameof(directory));
        }
        if (!Path.IsPathRooted(directory))
        {
            throw new ArgumentException("Path needs to be rooted", nameof(directory));
        }

        Directory = directory;
    }

    public string Directory { get; }

    public override string ToString() => Directory;

    public string Normalize() => Directory.Replace('/', Path.DirectorySeparatorChar);

    public bool IsSameDirectory(DirectoryPath other) =>
        string.Equals(ToFullPath(this), ToFullPath(other), StringComparison.OrdinalIgnoreCase);

    public static DirectoryPath Create(string path) => new(path);

    private static string ToFullPath(DirectoryPath path) =>
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(path.Normalize()));
}
