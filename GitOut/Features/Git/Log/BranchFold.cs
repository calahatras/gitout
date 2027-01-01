using System;
using System.Collections.Generic;

namespace GitOut.Features.Git.Log;

public sealed class BranchFold
{
    private BranchFold(GitHistoryEvent tip, IReadOnlyList<GitHistoryEvent> commits)
    {
        Tip = tip;
        Commits = commits;
        // Find only includes commits that have a parent
        Base = commits[^1].Parent!;
    }

    public GitHistoryEvent Tip { get; }

    public IReadOnlyList<GitHistoryEvent> Commits { get; }

    public GitHistoryEvent Base { get; }

    public static BranchFold? Find(GitHistoryEvent tip)
    {
        ArgumentNullException.ThrowIfNull(tip);
        if (tip.Branches.Count == 0 || tip is GitStash)
        {
            return null;
        }

        var commits = new List<GitHistoryEvent>();
        GitHistoryEvent previous = tip;
        GitHistoryEvent? current = tip.Parent;
        // Hiding a commit that anything else connects to would leave dangling lines in the graph.
        // Merge commits stay visible to keep the merged-in line attached, and the root commit so that
        // the tip always has a commit to connect to and diff against.
        while (
            current is { Parent: not null, MergedParent: null, Branches.Count: 0 } and not GitStash
            && current.Children.Count == 1
            && ReferenceEquals(current.Children[0], previous)
        )
        {
            commits.Add(current);
            previous = current;
            current = current.Parent;
        }

        return commits.Count > 0 ? new BranchFold(tip, commits) : null;
    }

    public static string KeyOf(GitBranchName branch) => $"{branch.Type}/{branch.Name}";
}
