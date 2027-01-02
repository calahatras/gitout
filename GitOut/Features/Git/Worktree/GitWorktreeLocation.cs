using System.IO;
using GitOut.Features.IO;

namespace GitOut.Features.Git.Worktree;

/// <summary>
/// Where a branch is checked out. Unlike <see cref="GitWorktree"/> it does not describe the
/// checked out branch or commit, so a <see cref="GitBranchName"/> can refer to it.
/// </summary>
/// <param name="Path">The root folder of the worktree.</param>
/// <param name="Exists">
/// Whether the folder was on disk when the location was read. Git keeps reporting a worktree
/// whose folder has been deleted until it is pruned.
/// </param>
public sealed record GitWorktreeLocation(DirectoryPath Path, bool Exists)
{
    /// <summary>
    /// Creates a location for <paramref name="path"/>, checking if the folder is on disk.
    /// </summary>
    /// <param name="path">The root folder of the worktree.</param>
    public static GitWorktreeLocation Read(DirectoryPath path) =>
        new(path, Directory.Exists(path.Directory));
}
