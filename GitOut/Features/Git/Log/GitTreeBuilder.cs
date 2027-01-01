using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace GitOut.Features.Git.Log;

public static class GitTreeBuilder
{
    public static IReadOnlyList<GitTreeEvent> Build(
        IEnumerable<GitHistoryEvent> log,
        IReadOnlySet<string> foldedBranches
    )
    {
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(foldedBranches);

        var stopwatch = Stopwatch.StartNew();
        IReadOnlyList<GitHistoryEvent> commits = log as IReadOnlyList<GitHistoryEvent> ?? [.. log];

        var folds = new Dictionary<GitHistoryEvent, BranchFold>(ReferenceEqualityComparer.Instance);
        var hidden = new HashSet<GitHistoryEvent>(ReferenceEqualityComparer.Instance);
        foreach (GitHistoryEvent commit in commits)
        {
            if (BranchFold.Find(commit) is not BranchFold fold)
            {
                continue;
            }
            folds.Add(commit, fold);
            if (IsFolded(commit, foldedBranches))
            {
                hidden.UnionWith(fold.Commits);
            }
        }

        var events = new List<GitTreeEvent>();
        IEnumerable<TreeBuildingLeaf> leafs = [];
        GitTreeEvent.ResetColors();
        foreach (GitHistoryEvent item in commits)
        {
            if (hidden.Contains(item))
            {
                continue;
            }
            BranchFold? fold = folds.GetValueOrDefault(item);
            var node = new GitTreeEvent(
                item,
                fold,
                fold is not null && IsFolded(item, foldedBranches)
            );
            leafs = node.Process(leafs);
            events.Add(node);
        }
        Trace.WriteLine($"Built git tree: {stopwatch.Elapsed.TotalMilliseconds}ms");

        return events;
    }

    private static bool IsFolded(GitHistoryEvent commit, IReadOnlySet<string> foldedBranches) =>
        foldedBranches.Count > 0
        && commit.Branches.Any(branch => foldedBranches.Contains(BranchFold.KeyOf(branch)));
}
