using System;
using System.Threading;
using System.Threading.Tasks;
using FakeItEasy;
using GitOut.Features.Git.Diff;
using GitOut.Features.IO;
using GitOut.Features.Material.Snackbar;
using GitOut.Features.Navigation;
using GitOut.Features.Wpf;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace GitOut.Features.Git.Stage;

public class RebaseContinueCommandTest
{
    private const string StagedFile =
        "1 M. N... 100644 100644 100644 039e0a7cc1b30b61b9ed15f627fbe1bc3ec356b0 9e8f761788fd8307e582e0402828237176e645e3 staged.txt";
    private const string ModifiedFile =
        "1 .M N... 100644 100644 100644 039e0a7cc1b30b61b9ed15f627fbe1bc3ec356b0 039e0a7cc1b30b61b9ed15f627fbe1bc3ec356b0 modified.txt";
    private const string UnmergedFile =
        "u UU N... 100644 100644 100644 100644 039e0a7cc1b30b61b9ed15f627fbe1bc3ec356b0 9e8f761788fd8307e582e0402828237176e645e3 26bfbac95f8721b022a70c2cd07ca4bc18edb5ff conflict.txt";
    private const string UntrackedFile = "? untracked.txt";

    [Test]
    public void IsRebaseInProgressShouldBeFalseWhenNotRebasing()
    {
        (GitStageViewModel actor, _, _) = CreateViewModel(false, StagedFile);

        Assert.That(actor.IsRebaseInProgress, Is.False);
        Assert.That(actor.CanContinueRebase, Is.False);
        Assert.That(actor.RebaseContinueCommand.CanExecute(null), Is.False);
    }

    [Test]
    public void IsRebaseInProgressShouldBeTrueWhenRebasing()
    {
        (GitStageViewModel actor, _, _) = CreateViewModel(true, StagedFile);

        Assert.That(actor.IsRebaseInProgress, Is.True);
    }

    [Test]
    public void CommitCommandShouldBeEnabledWhenNotRebasing()
    {
        (GitStageViewModel actor, _, _) = CreateViewModel(false, StagedFile);
        actor.CommitMessage = "message";

        Assert.That(actor.CommitCommand.CanExecute(null), Is.True);
    }

    [Test]
    public void CommitCommandShouldBeDisabledWhenRebasing()
    {
        (GitStageViewModel actor, _, _) = CreateViewModel(true, StagedFile);
        actor.CommitMessage = "message";

        Assert.That(actor.CommitCommand.CanExecute(null), Is.False);
    }

    [Test]
    public void RebaseContinueCommandShouldBeEnabledWhenEverythingIsStaged()
    {
        (GitStageViewModel actor, _, _) = CreateViewModel(true, StagedFile);

        Assert.That(actor.RebaseContinueCommand.CanExecute(null), Is.True);
    }

    [Test]
    public void RebaseContinueCommandShouldBeEnabledWhenOnlyUntrackedFilesRemain()
    {
        (GitStageViewModel actor, _, _) = CreateViewModel(true, StagedFile, UntrackedFile);

        Assert.That(actor.RebaseContinueCommand.CanExecute(null), Is.True);
    }

    [Test]
    public void RebaseContinueCommandShouldBeDisabledWhenThereAreMergeConflicts()
    {
        (GitStageViewModel actor, _, _) = CreateViewModel(true, StagedFile, UnmergedFile);

        Assert.That(actor.RebaseContinueCommand.CanExecute(null), Is.False);
    }

    [Test]
    public void RebaseContinueCommandShouldBeDisabledWhenThereAreUnstagedChanges()
    {
        (GitStageViewModel actor, _, _) = CreateViewModel(true, StagedFile, ModifiedFile);

        Assert.That(actor.RebaseContinueCommand.CanExecute(null), Is.False);
    }

    [TestCase(GitRebaseState.Completed, "Rebase completed")]
    [TestCase(
        GitRebaseState.Conflicted,
        "Rebase stopped on merge conflicts, resolve and stage them to continue"
    )]
    [TestCase(GitRebaseState.Stopped, "Rebase stopped: Stopped at 544577c...  # two")]
    public void RebaseContinueCommandShouldShowWhereRebaseStopped(
        GitRebaseState state,
        string message
    )
    {
        (GitStageViewModel actor, ISnackbarService snack, IGitRepository repository) =
            CreateViewModel(true, StagedFile);
        _ = A.CallTo(() => repository.RebaseContinueAsync())
            .Returns(new GitRebaseResult(state, "Stopped at 544577c...  # two"));

        actor.RebaseContinueCommand.Execute(null);

        _ = A.CallTo(() => repository.RebaseContinueAsync()).MustHaveHappenedOnceExactly();
        _ = A.CallTo(() => snack.Show(message)).MustHaveHappenedOnceExactly();
    }

    [Test]
    public void RebaseContinueCommandShouldShowErrorAndRefreshWhenRebaseCannotContinue()
    {
        (GitStageViewModel actor, ISnackbarService snack, IGitRepository repository) =
            CreateViewModel(true, StagedFile);
        var error = new InvalidOperationException("fatal: no rebase in progress");
        _ = A.CallTo(() => repository.RebaseContinueAsync()).ThrowsAsync(error);
        Fake.ClearRecordedCalls(repository);

        actor.RebaseContinueCommand.Execute(null);

        _ = A.CallTo(() => snack.ShowError(error.Message, error, A<TimeSpan?>._))
            .MustHaveHappenedOnceExactly();
        _ = A.CallTo(() => repository.StatusAsync()).MustHaveHappenedOnceExactly();
        _ = A.CallTo(() => repository.IsRebaseInProgressAsync()).MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task SelectingConflictedFileShouldDiffAgainstOurs()
    {
        (GitStageViewModel actor, _, IGitRepository repository) = CreateViewModel(
            true,
            UnmergedFile
        );
        var diffOptions = new TaskCompletionSource<DiffOptions>();
        _ = A.CallTo(() =>
                repository.DiffAsync(
                    A<RelativeDirectoryPath>._,
                    A<DiffOptions>._,
                    A<CancellationToken>._
                )
            )
            .Invokes(
                (RelativeDirectoryPath _, DiffOptions options, CancellationToken _) =>
                    diffOptions.TrySetResult(options)
            )
            .Returns(GitDiffResult.Builder().Build());

        _ = actor.WorkspaceFiles.MoveCurrentToFirst();
        actor.SelectedChange = (StatusChangeViewModel)actor.WorkspaceFiles.CurrentItem;

        DiffOptions result = await diffOptions.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.That(result.GetArguments(), Does.Contain("--ours"));
    }

    private static (GitStageViewModel, ISnackbarService, IGitRepository) CreateViewModel(
        bool isRebasing,
        params string[] statusLines
    )
    {
        IGitRepository repository = A.Fake<IGitRepository>();
        GitStatusChange[] changes = Array.ConvertAll(statusLines, line =>
            GitStatusChange.Parse(line).Build()
        );
        _ = A.CallTo(() => repository.StatusAsync()).Returns(new GitStatusResult(changes));
        _ = A.CallTo(() => repository.IsRebaseInProgressAsync()).Returns(isRebasing);
        _ = A.CallTo(() => repository.WorkingDirectory)
            .Returns(DirectoryPath.Create("C:\\Wrapper"));

        var stageOptions = new GitStagePageOptions(repository);
        INavigationService navigation = A.Fake<INavigationService>();
        _ = A.CallTo(() =>
                navigation.GetOptions<GitStagePageOptions>(typeof(GitStagePage).FullName!)
            )
            .Returns(stageOptions);

        ITitleService title = A.Fake<ITitleService>();
        IGitRepositoryWatcherProvider watchProvider = A.Fake<IGitRepositoryWatcherProvider>();
        _ = A.CallTo(() =>
                watchProvider.PrepareWatchRepositoryChanges(
                    repository,
                    A<RepositoryWatcherOptions>.Ignored
                )
            )
            .Returns(A.Fake<IRepositoryWatcher>());

        ISnackbarService snack = A.Fake<ISnackbarService>();
        IOptionsMonitor<GitStageOptions> options = A.Fake<IOptionsMonitor<GitStageOptions>>();
        _ = A.CallTo(() => options.CurrentValue)
            .Returns(new GitStageOptions { ShowSpacesAsDots = false });

        var vm = new GitStageViewModel(navigation, title, watchProvider, snack, options);
        vm.Navigated(NavigationType.Initial);
        return (vm, snack, repository);
    }
}
