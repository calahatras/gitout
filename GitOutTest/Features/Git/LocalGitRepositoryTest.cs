using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FakeItEasy;
using GitOut.Features.Diagnostics;
using GitOut.Features.Git.Diagnostics;
using GitOut.Features.Git.Diff;
using GitOut.Features.IO;
using NUnit.Framework;

namespace GitOut.Features.Git;

public class LocalGitRepositoryTest
{
    [Test]
    public async Task ExecuteListDiffChangesAsyncShouldCreateCorrectCommand()
    {
        var path = DirectoryPath.Create("c:\\path\\to\\repo");

        IProcessFactory<IGitProcess> processFactory = A.Fake<IProcessFactory<IGitProcess>>();
        IGitProcess process = A.Fake<IGitProcess>();
        string[] output = [];
        _ = A.CallTo(() => process.ReadLinesAsync(default)).Returns(output.ToAsyncEnumerable());
        Captured<ProcessOptions> capturedProcessOptions = A.Captured<ProcessOptions>();
        _ = A.CallTo(() => processFactory.Create(path, capturedProcessOptions._)).Returns(process);

        var actor = LocalGitRepository.InitializeFromPath(path, processFactory);

        GitObjectId change1 = GitCommitId.FromHash(new string('b', 40));
        GitObjectId change2 = GitCommitId.FromHash(new string('c', 40));

        IAsyncEnumerable<GitDiffFileEntry> result = actor.ListDiffChangesAsync(
            change1,
            change2,
            null
        );
        await foreach (GitDiffFileEntry item in result) { }

        Assert.That(
            capturedProcessOptions.Values[0].Arguments,
            Is.EqualTo(
                "--no-optional-locks diff-tree --no-color -z cccccccccccccccccccccccccccccccccccccccc bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
            )
        );
        _ = A.CallTo(() => processFactory.Create(path, capturedProcessOptions._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task DiffAsyncShouldUseNoIndexForTwoFiles()
    {
        var path = DirectoryPath.Create("c:\\path\\to\\repo");

        IProcessFactory<IGitProcess> processFactory = A.Fake<IProcessFactory<IGitProcess>>();
        IGitProcess process = A.Fake<IGitProcess>();
        string[] output = [];
        _ = A.CallTo(() => process.ReadLinesAsync(default)).Returns(output.ToAsyncEnumerable());
        Captured<ProcessOptions> capturedProcessOptions = A.Captured<ProcessOptions>();
        _ = A.CallTo(() => processFactory.Create(path, capturedProcessOptions._)).Returns(process);

        var actor = LocalGitRepository.InitializeFromPath(path, processFactory);

        var source = RelativeDirectoryPath.Create("file1.txt");
        var destination = RelativeDirectoryPath.Create("file2.txt");

        _ = await actor.DiffAsync(source, destination, DiffOptions.Builder().Build());

        Assert.That(
            capturedProcessOptions.Values[0].Arguments,
            Is.EqualTo("--no-optional-locks diff --no-index --no-color  -- file1.txt file2.txt")
        );
        _ = A.CallTo(() => processFactory.Create(path, capturedProcessOptions._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task CherryPickAsyncShouldCreateCorrectCommandWithNoOptions()
    {
        var path = DirectoryPath.Create("c:\\path\\to\\repo");

        IProcessFactory<IGitProcess> processFactory = A.Fake<IProcessFactory<IGitProcess>>();
        IGitProcess process = A.Fake<IGitProcess>();
        _ = A.CallTo(() => process.ExecuteAsync(default))
            .Returns(
                new ProcessEventArgs(
                    "git",
                    path,
                    ProcessOptions.Builder().Build(),
                    System.DateTimeOffset.Now,
                    System.TimeSpan.Zero,
                    new System.Text.StringBuilder(),
                    [],
                    []
                )
            );
        Captured<ProcessOptions> capturedProcessOptions = A.Captured<ProcessOptions>();
        _ = A.CallTo(() => processFactory.Create(path, capturedProcessOptions._)).Returns(process);

        var actor = LocalGitRepository.InitializeFromPath(path, processFactory);

        await actor.CherryPickAsync(["hash1", "hash2"]);

        Assert.That(
            capturedProcessOptions.Values[0].Arguments,
            Is.EqualTo("cherry-pick hash1 hash2")
        );
        _ = A.CallTo(() => processFactory.Create(path, capturedProcessOptions._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task CherryPickAsyncShouldCreateCorrectCommandWithAdvancedOptions()
    {
        var path = DirectoryPath.Create("c:\\path\\to\\repo");

        IProcessFactory<IGitProcess> processFactory = A.Fake<IProcessFactory<IGitProcess>>();
        IGitProcess process = A.Fake<IGitProcess>();
        _ = A.CallTo(() => process.ExecuteAsync(default))
            .Returns(
                new ProcessEventArgs(
                    "git",
                    path,
                    ProcessOptions.Builder().Build(),
                    System.DateTimeOffset.Now,
                    System.TimeSpan.Zero,
                    new System.Text.StringBuilder(),
                    [],
                    []
                )
            );
        Captured<ProcessOptions> capturedProcessOptions = A.Captured<ProcessOptions>();
        _ = A.CallTo(() => processFactory.Create(path, capturedProcessOptions._)).Returns(process);

        var actor = LocalGitRepository.InitializeFromPath(path, processFactory);

        var options = new GitCherryPickOptions(
            Edit: true,
            NoCommit: true,
            MainlineParentNumber: 1,
            AppendCherryPickLine: true,
            FastForward: true
        );

        await actor.CherryPickAsync(["hash1"], options);

        Assert.That(
            capturedProcessOptions.Values[0].Arguments,
            Is.EqualTo("cherry-pick --edit --no-commit -m 1 -x --ff hash1")
        );
        _ = A.CallTo(() => processFactory.Create(path, capturedProcessOptions._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task CherryPickContinueAsyncShouldCreateCorrectCommand()
    {
        var path = DirectoryPath.Create("c:\\path\\to\\repo");
        IProcessFactory<IGitProcess> processFactory = A.Fake<IProcessFactory<IGitProcess>>();
        IGitProcess process = A.Fake<IGitProcess>();
        _ = A.CallTo(() => process.ExecuteAsync(default))
            .Returns(
                new ProcessEventArgs(
                    "git",
                    path,
                    ProcessOptions.Builder().Build(),
                    System.DateTimeOffset.Now,
                    System.TimeSpan.Zero,
                    new System.Text.StringBuilder(),
                    [],
                    []
                )
            );
        Captured<ProcessOptions> capturedProcessOptions = A.Captured<ProcessOptions>();
        _ = A.CallTo(() => processFactory.Create(path, capturedProcessOptions._)).Returns(process);
        var actor = LocalGitRepository.InitializeFromPath(path, processFactory);

        await actor.CherryPickContinueAsync();

        Assert.That(
            capturedProcessOptions.Values[0].Arguments,
            Is.EqualTo("cherry-pick --continue")
        );
    }

    [Test]
    public async Task CherryPickSkipAsyncShouldCreateCorrectCommand()
    {
        var path = DirectoryPath.Create("c:\\path\\to\\repo");
        IProcessFactory<IGitProcess> processFactory = A.Fake<IProcessFactory<IGitProcess>>();
        IGitProcess process = A.Fake<IGitProcess>();
        _ = A.CallTo(() => process.ExecuteAsync(default))
            .Returns(
                new ProcessEventArgs(
                    "git",
                    path,
                    ProcessOptions.Builder().Build(),
                    System.DateTimeOffset.Now,
                    System.TimeSpan.Zero,
                    new System.Text.StringBuilder(),
                    [],
                    []
                )
            );
        Captured<ProcessOptions> capturedProcessOptions = A.Captured<ProcessOptions>();
        _ = A.CallTo(() => processFactory.Create(path, capturedProcessOptions._)).Returns(process);
        var actor = LocalGitRepository.InitializeFromPath(path, processFactory);

        await actor.CherryPickSkipAsync();

        Assert.That(capturedProcessOptions.Values[0].Arguments, Is.EqualTo("cherry-pick --skip"));
    }

    [Test]
    public async Task CherryPickAbortAsyncShouldCreateCorrectCommand()
    {
        var path = DirectoryPath.Create("c:\\path\\to\\repo");
        IProcessFactory<IGitProcess> processFactory = A.Fake<IProcessFactory<IGitProcess>>();
        IGitProcess process = A.Fake<IGitProcess>();
        _ = A.CallTo(() => process.ExecuteAsync(default))
            .Returns(
                new ProcessEventArgs(
                    "git",
                    path,
                    ProcessOptions.Builder().Build(),
                    System.DateTimeOffset.Now,
                    System.TimeSpan.Zero,
                    new System.Text.StringBuilder(),
                    [],
                    []
                )
            );
        Captured<ProcessOptions> capturedProcessOptions = A.Captured<ProcessOptions>();
        _ = A.CallTo(() => processFactory.Create(path, capturedProcessOptions._)).Returns(process);
        var actor = LocalGitRepository.InitializeFromPath(path, processFactory);

        await actor.CherryPickAbortAsync();

        Assert.That(capturedProcessOptions.Values[0].Arguments, Is.EqualTo("cherry-pick --abort"));
    }

    [Test]
    public async Task CherryPickQuitAsyncShouldCreateCorrectCommand()
    {
        var path = DirectoryPath.Create("c:\\path\\to\\repo");
        IProcessFactory<IGitProcess> processFactory = A.Fake<IProcessFactory<IGitProcess>>();
        IGitProcess process = A.Fake<IGitProcess>();
        _ = A.CallTo(() => process.ExecuteAsync(default))
            .Returns(
                new ProcessEventArgs(
                    "git",
                    path,
                    ProcessOptions.Builder().Build(),
                    System.DateTimeOffset.Now,
                    System.TimeSpan.Zero,
                    new System.Text.StringBuilder(),
                    [],
                    []
                )
            );
        Captured<ProcessOptions> capturedProcessOptions = A.Captured<ProcessOptions>();
        _ = A.CallTo(() => processFactory.Create(path, capturedProcessOptions._)).Returns(process);
        var actor = LocalGitRepository.InitializeFromPath(path, processFactory);

        await actor.CherryPickQuitAsync();

        Assert.That(capturedProcessOptions.Values[0].Arguments, Is.EqualTo("cherry-pick --quit"));
    }

    [Test]
    public async Task LogAsyncShouldReadWorktreeOfBranches()
    {
        var path = DirectoryPath.Create("c:\\path\\to\\repo");
        string existing = Path.GetTempPath();
        string missing = Path.Combine(existing, $"gitout-missing-{Guid.NewGuid():N}");
        string hash = new('a', 40);

        IProcessFactory<IGitProcess> processFactory = A.Fake<IProcessFactory<IGitProcess>>();
        _ = A.CallTo(() => processFactory.Create(path, A<ProcessOptions>._))
            .ReturnsLazily(() => CreateProcess());
        _ = A.CallTo(() =>
                processFactory.Create(
                    path,
                    A<ProcessOptions>.That.Matches(o => o.Arguments.Contains("--date-order"))
                )
            )
            .Returns(CreateProcess(hash, "1613333029", "user", "user@example.com", "subject"));
        _ = A.CallTo(() =>
                processFactory.Create(
                    path,
                    A<ProcessOptions>.That.Matches(o => o.Arguments.Contains("for-each-ref"))
                )
            )
            .Returns(
                CreateProcess(
                    $"{hash}|refs/heads/existing||{existing}",
                    $"{hash}|refs/heads/missing||{missing}",
                    $"{hash}|refs/heads/none||"
                )
            );

        IEnumerable<GitHistoryEvent> history = await LocalGitRepository
            .InitializeFromPath(path, processFactory)
            .LogAsync(new LogOptions());

        IList<GitBranchName> branches = history.Single().Branches;
        Assert.That(
            branches.Select(b => (b.Name, b.Worktree?.Path.Directory, b.Worktree?.Exists)),
            Is.EqualTo(
                new (string, string?, bool?)[]
                {
                    ("existing", existing, true),
                    ("missing", missing, false),
                    ("none", null, null),
                }
            )
        );

        static IGitProcess CreateProcess(params string[] lines)
        {
            IGitProcess process = A.Fake<IGitProcess>();
            _ = A.CallTo(() => process.ReadLinesAsync(default)).Returns(lines.ToAsyncEnumerable());
            return process;
        }
    }
}
