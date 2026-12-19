using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace GitOut.Features.Git.Log;

public class GitTreeBuilderTest
{
    private static readonly IReadOnlySet<string> NoFolds = new HashSet<string>();

    [Test]
    public void FindShouldFoldFirstParentChainUntilForkPoint()
    {
        History history = new History()
            .Commit("3", "2", branches: ["refs/heads/feature"])
            .Commit("4", "1", branches: ["refs/heads/main"])
            .Commit("2", "1a")
            .Commit("1a", "1")
            .Commit("1", "0")
            .Commit("0", null)
            .Resolve();

        BranchFold? fold = BranchFold.Find(history["3"]);

        Assert.That(fold, Is.Not.Null);
        Assert.That(fold!.Tip, Is.SameAs(history["3"]));
        Assert.That(fold.Commits, Is.EqualTo(new[] { history["2"], history["1a"] }));
        Assert.That(fold.Base, Is.SameAs(history["1"]));
    }

    [Test]
    public void FindShouldNotFoldRootCommit()
    {
        History history = new History()
            .Commit("2", "1", branches: ["refs/heads/main"])
            .Commit("1", "0")
            .Commit("0", null)
            .Resolve();

        BranchFold? fold = BranchFold.Find(history["2"]);

        Assert.That(fold!.Commits, Is.EqualTo(new[] { history["1"] }));
        Assert.That(fold.Base, Is.SameAs(history["0"]));
    }

    [Test]
    public void FindShouldStopAtCommitWithBranchLabel()
    {
        History history = new History()
            .Commit("3", "2", branches: ["refs/heads/feature"])
            .Commit("2", "1")
            .Commit("1", "0", branches: ["refs/remotes/origin/feature"])
            .Commit("0", null)
            .Resolve();

        BranchFold? fold = BranchFold.Find(history["3"]);

        Assert.That(fold!.Commits, Is.EqualTo(new[] { history["2"] }));
        Assert.That(fold.Base, Is.SameAs(history["1"]));
    }

    [Test]
    public void FindShouldStopAtMergeCommit()
    {
        History history = new History()
            .Commit("4", "3", branches: ["refs/heads/main"])
            .Commit("3", "1", merge: "2")
            .Commit("2", "0")
            .Commit("1", "0")
            .Commit("0", null)
            .Resolve();

        BranchFold? fold = BranchFold.Find(history["4"]);

        Assert.That(fold, Is.Null);
    }

    [Test]
    public void FindShouldReturnNullForCommitWithoutBranch()
    {
        History history = new History().Commit("1", "0").Commit("0", null).Resolve();

        Assert.That(BranchFold.Find(history["1"]), Is.Null);
    }

    [Test]
    public void BuildShouldKeepAllCommitsWhenNothingIsFolded()
    {
        History history = new History()
            .Commit("3", "2", branches: ["refs/heads/feature"])
            .Commit("2", "1")
            .Commit("1", "0")
            .Commit("0", null)
            .Resolve();

        IReadOnlyList<GitTreeEvent> rows = GitTreeBuilder.Build(history.Log, NoFolds);

        Assert.That(rows.Select(r => r.Event), Is.EqualTo(history.Log));
        Assert.That(rows[0].CanFold, Is.True);
        Assert.That(rows[0].IsFolded, Is.False);
        Assert.That(rows[0].FoldedCount, Is.EqualTo(2));
        Assert.That(rows[0].VisibleParent, Is.SameAs(history["2"]));
    }

    [Test]
    public void BuildShouldHideFoldedCommitsAndConnectTipToBase()
    {
        History history = new History()
            .Commit("3", "2", branches: ["refs/heads/feature"])
            .Commit("4", "1", branches: ["refs/heads/main"])
            .Commit("2", "1a")
            .Commit("1a", "1")
            .Commit("1", "0")
            .Commit("0", null)
            .Resolve();

        IReadOnlyList<GitTreeEvent> rows = GitTreeBuilder.Build(
            history.Log,
            new HashSet<string> { "heads/feature" }
        );

        Assert.That(
            rows.Select(r => r.Event),
            Is.EqualTo(new[] { history["3"], history["4"], history["1"], history["0"] })
        );
        GitTreeEvent tip = rows[0];
        Assert.That(tip.IsFolded, Is.True);
        Assert.That(tip.VisibleParent, Is.SameAs(history["1"]));
        Assert.That(tip.FoldDescription, Is.EqualTo("Unfold 2 hidden commits"));

        // both the folded feature line and the main line end in the fork point
        GitTreeEvent forkPoint = rows[2];
        Assert.That(forkPoint.Nodes.Count(n => n.IsCommit && n.Top is not null), Is.EqualTo(2));
    }

    [Test]
    public void BuildShouldFoldCommitWhenAnyOfItsBranchesIsFolded()
    {
        History history = new History()
            .Commit("2", "1", branches: ["refs/heads/main", "refs/remotes/origin/main"])
            .Commit("1", "0")
            .Commit("0", null)
            .Resolve();

        IReadOnlyList<GitTreeEvent> rows = GitTreeBuilder.Build(
            history.Log,
            new HashSet<string> { "remotes/origin/main" }
        );

        Assert.That(rows.Select(r => r.Event), Is.EqualTo(new[] { history["2"], history["0"] }));
    }

    private sealed class History
    {
        private readonly List<(
            string Id,
            string? Parent,
            string? Merge,
            string[] Branches
        )> commits = [];
        private readonly Dictionary<string, GitHistoryEvent> byName = [];

        public List<GitHistoryEvent> Log { get; } = [];

        public GitHistoryEvent this[string name] => byName[name];

        public History Commit(
            string id,
            string? parent,
            string? merge = null,
            string[]? branches = null
        )
        {
            commits.Add((id, parent, merge, branches ?? []));
            return this;
        }

        public History Resolve()
        {
            foreach ((string id, string? parent, string? merge, string[] branches) in commits)
            {
                string hash = Hash(id);
                if (parent is not null)
                {
                    hash += Hash(parent);
                }
                if (merge is not null)
                {
                    hash += " " + Hash(merge);
                }
                GitHistoryEvent commit = GitHistoryEvent
                    .Builder()
                    .ParseHash(hash)
                    .ParseDate(1613333029)
                    .ParseAuthorName("user")
                    .ParseAuthorEmail("user@example.com")
                    .ParseSubject($"commit {id}")
                    .Build();
                foreach (string branch in branches)
                {
                    commit.Branches.Add(GitBranchName.Create(branch));
                }
                byName.Add(id, commit);
                Log.Add(commit);
            }

            var byId = Log.ToDictionary(c => c.Id);
            foreach (GitHistoryEvent commit in Log)
            {
                commit.ResolveParents(byId);
            }
            return this;
        }

        private static string Hash(string name) => name.PadRight(40, '0');
    }
}
