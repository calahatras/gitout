using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using FakeItEasy;
using GitOut.Features.Diagnostics;
using GitOut.Features.Git.Diagnostics;
using GitOut.Features.IO;
using NUnit.Framework;

namespace GitOut.Features.Git;

public class LocalGitRepositoryRebaseTest
{
    private const string RebaseFoldersCommand =
        "rev-parse --git-path rebase-merge --git-path rebase-apply";
    private const string ContinueCommand = "-c core.editor=true rebase --continue";
    private const string UnmergedFile =
        "u UU N... 100644 100644 100644 100644 039e0a7cc1b30b61b9ed15f627fbe1bc3ec356b0 9e8f761788fd8307e582e0402828237176e645e3 26bfbac95f8721b022a70c2cd07ca4bc18edb5ff a";

    private string root = null!;

    [SetUp]
    public void CreateRepositoryFolder()
    {
        root = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        _ = Directory.CreateDirectory(Path.Combine(root, ".git"));
    }

    [TearDown]
    public void DeleteRepositoryFolder() => Directory.Delete(root, true);

    [TestCase(ExpectedResult = false)]
    [TestCase("rebase-merge", ExpectedResult = true)]
    [TestCase("rebase-apply", ExpectedResult = true)]
    [TestCase("rebase-apply", "rebase-apply/applying", ExpectedResult = false)]
    public async Task<bool> IsRebaseInProgressAsyncShouldCheckRebaseFolders(params string[] paths)
    {
        foreach (string path in paths)
        {
            string fullPath = Path.Combine(root, ".git", path);
            if (path.EndsWith("applying", StringComparison.Ordinal))
            {
                await File.WriteAllTextAsync(fullPath, string.Empty);
            }
            else
            {
                _ = Directory.CreateDirectory(fullPath);
            }
        }

        return await CreateRepository().IsRebaseInProgressAsync();
    }

    [Test]
    public async Task RebaseContinueAsyncShouldCompleteWhenRebaseIsNoLongerInProgress()
    {
        LocalGitRepository actor = CreateRepository(
            error: ["Rebasing (3/3)", "Successfully rebased and updated refs/heads/topic."]
        );

        GitRebaseResult result = await actor.RebaseContinueAsync();

        Assert.That(result.State, Is.EqualTo(GitRebaseState.Completed));
    }

    [Test]
    public async Task RebaseContinueAsyncShouldBeConflictedWhenNextCommitConflicts()
    {
        StartRebase();
        LocalGitRepository actor = CreateRepository(
            output: ["Auto-merging a", "CONFLICT (content): Merge conflict in a"],
            error:
            [
                "Rebasing (2/3)",
                "error: could not apply 93d6322... two",
                "Could not apply 93d6322... # two",
            ],
            status: UnmergedFile
        );

        GitRebaseResult result = await actor.RebaseContinueAsync();

        Assert.That(result.State, Is.EqualTo(GitRebaseState.Conflicted));
    }

    [Test]
    public async Task RebaseContinueAsyncShouldBeStoppedWhenNextCommitShouldBeEdited()
    {
        StartRebase();
        LocalGitRepository actor = CreateRepository(
            error: ["Rebasing (2/3)", "Stopped at 544577c...  # two"]
        );

        GitRebaseResult result = await actor.RebaseContinueAsync();

        Assert.That(result.State, Is.EqualTo(GitRebaseState.Stopped));
        Assert.That(result.Output, Does.Contain("Stopped at 544577c...  # two"));
    }

    [Test]
    public async Task RebaseContinueAsyncShouldUseOutputWhenGitRefusesWithoutError()
    {
        StartRebase();
        LocalGitRepository actor = CreateRepository(
            output:
            [
                "You must edit all merge conflicts and then",
                "mark them as resolved using git add",
            ]
        );

        GitRebaseResult result = await actor.RebaseContinueAsync();

        Assert.That(result.State, Is.EqualTo(GitRebaseState.Stopped));
        Assert.That(result.Output, Does.StartWith("You must edit all merge conflicts"));
    }

    [Test]
    public void RebaseContinueAsyncShouldThrowWhenNoRebaseIsInProgress()
    {
        LocalGitRepository actor = CreateRepository(error: ["fatal: no rebase in progress"]);

        Assert.That(actor.RebaseContinueAsync, Throws.InvalidOperationException);
    }

    private void StartRebase() =>
        Directory.CreateDirectory(Path.Combine(root, ".git", "rebase-merge"));

    private LocalGitRepository CreateRepository(
        string[]? output = null,
        string[]? error = null,
        params string[] status
    )
    {
        var path = DirectoryPath.Create(root);
        IProcessFactory<IGitProcess> processFactory = A.Fake<IProcessFactory<IGitProcess>>();

        IGitProcess rebaseFolders = CreateProcess(processFactory, path, RebaseFoldersCommand);
        string[] folders = [".git/rebase-merge", ".git/rebase-apply"];
        _ = A.CallTo(() => rebaseFolders.ReadLinesAsync(default))
            .Returns(folders.ToAsyncEnumerable());

        IGitProcess statusProcess = CreateProcess(processFactory, path, "status");
        _ = A.CallTo(() => statusProcess.ReadLinesAsync(default))
            .Returns(status.ToAsyncEnumerable());

        IGitProcess continueProcess = CreateProcess(processFactory, path, ContinueCommand);
        _ = A.CallTo(() => continueProcess.ExecuteAsync(default))
            .Returns(
                new ProcessEventArgs(
                    "git",
                    path,
                    ProcessOptions.FromArguments(ContinueCommand),
                    DateTimeOffset.Now,
                    TimeSpan.Zero,
                    new StringBuilder(),
                    output ?? [],
                    error ?? []
                )
            );

        return LocalGitRepository.InitializeFromPath(path, processFactory);
    }

    private static IGitProcess CreateProcess(
        IProcessFactory<IGitProcess> processFactory,
        DirectoryPath path,
        string command
    )
    {
        IGitProcess process = A.Fake<IGitProcess>();
        _ = A.CallTo(() =>
                processFactory.Create(
                    path,
                    A<ProcessOptions>.That.Matches(options => options.Arguments.Contains(command))
                )
            )
            .Returns(process);
        return process;
    }
}
