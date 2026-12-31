using System;
using System.IO;
using GitOut.Features.IO;

namespace GitOut.Features.Git.Worktree;

/// <summary>
/// A working tree attached to a repository, as listed by <c>git worktree list</c>.
/// </summary>
/// <param name="Path">The root folder of the worktree.</param>
/// <param name="Hash">The commit that HEAD points to in the worktree.</param>
/// <param name="Branch">The checked out branch, or a placeholder name when detached.</param>
/// <param name="Created">
/// When the worktree was added (UTC), or <see langword="null"/> when it could not be determined,
/// for example when the worktree folder has been deleted.
/// </param>
public sealed record GitWorktree(
    DirectoryPath Path,
    GitObjectId Hash,
    GitBranchName Branch,
    DateTimeOffset? Created = null
)
{
    /// <summary>
    /// Reads when a worktree was added from the creation time of the <c>.git</c> entry in its root.
    /// </summary>
    /// <remarks>
    /// Git does not record when a worktree was added, but <c>git worktree add</c> writes a
    /// <c>.git</c> file into the new folder (the main worktree has a <c>.git</c> directory created
    /// by <c>git init</c>/<c>git clone</c>). That entry is never rewritten by normal git
    /// operations, so its creation time is a reliable stand-in for the date the worktree was added.
    /// </remarks>
    /// <param name="path">The root folder of the worktree.</param>
    /// <returns>The creation time in UTC, or <see langword="null"/> if there is no readable <c>.git</c> entry.</returns>
    public static DateTimeOffset? ReadCreatedDate(DirectoryPath path)
    {
        string gitPath = System.IO.Path.Combine(path.Normalize(), ".git");
        try
        {
            FileSystemInfo entry = File.Exists(gitPath)
                ? new FileInfo(gitPath)
                : new DirectoryInfo(gitPath);
            return entry.Exists ? new DateTimeOffset(entry.CreationTimeUtc, TimeSpan.Zero) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // A missing date should never stop the worktree list from showing
            return null;
        }
    }
}
