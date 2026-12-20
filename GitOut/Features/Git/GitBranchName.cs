using System;
using System.Text.RegularExpressions;
using GitOut.Features.IO;

namespace GitOut.Features.Git;

public class GitBranchName
{
    private const string LocalBranchType = "heads";
    private const string RemoteBranchType = "remotes";

    private static readonly Regex ValidBranchName = new(
        "^([\\w\\d\\(])(?:[\\w\\d\\- +@&\\/\\{}.\\(\\)]+)(?<![\\/\\.])$"
    );

    private GitBranchName(
        string type,
        string name,
        GitBranchName? upstream = null,
        DirectoryPath? worktreePath = null
    )
    {
        if (name.Length <= 1)
        {
            throw new ArgumentException("Name must be longer than one character", nameof(name));
        }
        if (!IsValid(name))
        {
            throw new ArgumentException("Name is not a valid branch name match", nameof(name));
        }
        Type = type;
        Name = name;
        Upstream = upstream;
        WorktreePath = worktreePath;
        IconResource = type switch
        {
            LocalBranchType => "SourceCommitLocal",
            RemoteBranchType => "CheckNetwork",
            _ => "Archive",
        };
    }

    public string Type { get; }
    public string Name { get; }
    public GitBranchName? Upstream { get; }

    /// <summary>
    /// Path of the worktree where this branch is currently checked out, or <c>null</c> if the
    /// branch is not checked out in any worktree.
    /// </summary>
    public DirectoryPath? WorktreePath { get; }

    public bool HasWorktree => WorktreePath is not null;

    public string IconResource { get; }

    public bool IsLocalBranchType => Type == LocalBranchType;

    public bool IsRemoteBranchType => Type == RemoteBranchType;

    public static bool IsValid(string? name) =>
        name is not null && name.Length > 1 && ValidBranchName.IsMatch(name);

    public static GitBranchName Create(
        string name,
        GitBranchName? upstream = null,
        DirectoryPath? worktreePath = null
    )
    {
        if (!name.StartsWith("refs"))
        {
            throw new ArgumentException($"Invalid start of branch name {name}", nameof(name));
        }
        string[] parts = name.Split('/', 3);
        return parts.Length > 2
            ? new GitBranchName(parts[1], parts[2], upstream, worktreePath)
            : new GitBranchName(parts[1], parts[1], upstream, worktreePath);
    }

    public static GitBranchName CreateLocal(string name) => new(LocalBranchType, name);
}
