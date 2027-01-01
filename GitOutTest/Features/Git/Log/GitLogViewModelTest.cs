using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;
using FakeItEasy;
using GitOut.Features.Git.Stage;
using GitOut.Features.Git.Worktree;
using GitOut.Features.IO;
using GitOut.Features.Material.Snackbar;
using GitOut.Features.Navigation;
using GitOut.Features.Options;
using GitOut.Features.Settings;
using GitOut.Features.Text;
using GitOut.Features.Wpf;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace GitOut.Features.Git.Log;

public class GitLogViewModelTest
{
#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.
    // Note: Fields are initialized in the Setup method, which is called before each test.
    private IGitRepository repository;
    private INavigationService navigationService;
    private ISnackbarService snackbarService;
    private IOptionsWriter<GitStageOptions> updateStageOptions;
    private ITitleService titleService;
    private IGitRepositoryWatcherProvider watchProvider;
    private IGitRepositoryFactory repositoryFactory;
    private IOptionsMonitor<GitStageOptions> stagingOptions;
    private IOptionsMonitor<WorktreeOptions> worktreeOptions;
#pragma warning restore CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.

    [SetUp]
    [MemberNotNull(
        nameof(repository),
        nameof(navigationService),
        nameof(snackbarService),
        nameof(updateStageOptions),
        nameof(titleService),
        nameof(watchProvider),
        nameof(stagingOptions)
    )]
    public void Setup()
    {
        repository = A.Fake<IGitRepository>();
        _ = A.CallTo(() => repository.Name).Returns("fake-repo");

        navigationService = A.Fake<INavigationService>();
        var options = new GitLogPageOptions(repository);
        _ = A.CallTo(() =>
                navigationService.GetOptions<GitLogPageOptions>(typeof(GitLogPage).FullName!)
            )
            .Returns(options);

        snackbarService = A.Fake<ISnackbarService>();
        updateStageOptions = A.Fake<IOptionsWriter<GitStageOptions>>();
        titleService = A.Fake<ITitleService>();

        watchProvider = A.Fake<IGitRepositoryWatcherProvider>();
        IRepositoryWatcher watcher = A.Fake<IRepositoryWatcher>();
        _ = A.CallTo(() =>
                watchProvider.PrepareWatchRepositoryChanges(
                    repository,
                    A<RepositoryWatcherOptions>._
                )
            )
            .Returns(watcher);

        repositoryFactory = A.Fake<IGitRepositoryFactory>();
        stagingOptions = A.Fake<IOptionsMonitor<GitStageOptions>>();
        _ = A.CallTo(() => stagingOptions.CurrentValue).Returns(new GitStageOptions());
        worktreeOptions = A.Fake<IOptionsMonitor<WorktreeOptions>>();
    }

    [Test]
    public async Task CherryPickCommand_ShouldCallRepository_AndShowSuccessSnackbar()
    {
        IOptionsMonitor<GitLogOptions> logOptions = A.Fake<IOptionsMonitor<GitLogOptions>>();

        // Arrange
        var viewModel = new GitLogViewModel(
            navigationService,
            titleService,
            watchProvider,
            repositoryFactory,
            snackbarService,
            stagingOptions,
            updateStageOptions,
            logOptions,
            worktreeOptions
        );

        GitHistoryEvent commit = GitHistoryEvent
            .Builder()
            .ParseHash(new string('a', 40))
            .ParseDate(1613333029)
            .ParseAuthorName("user")
            .ParseAuthorEmail("user@example.com")
            .ParseSubject("test commit")
            .Build();

        var treeEvent = new GitTreeEvent(commit);
        viewModel.SelectedLogEntries.Add(treeEvent);

        var tcs = new TaskCompletionSource<bool>();
        _ = A.CallTo(() => repository.CherryPickAsync(A<IEnumerable<string>>._, null))
            .Invokes(() => tcs.SetResult(true));

        // Act
        viewModel.CherryPickCommand.Execute(null);

        _ = await tcs.Task;

        // Assert
        _ = A.CallTo(() =>
                repository.CherryPickAsync(
                    A<IEnumerable<string>>.That.Matches(e => e.First() == commit.Id.Hash),
                    null
                )
            )
            .MustHaveHappenedOnceExactly();

        _ = A.CallTo(() => snackbarService.ShowSuccess("Cherry-pick completed successfully"))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task CherryPickCommand_ShouldHandleConflict_AndShowActionSnackbar()
    {
        IOptionsMonitor<GitLogOptions> logOptions = A.Fake<IOptionsMonitor<GitLogOptions>>();
        // Arrange
        var viewModel = new GitLogViewModel(
            navigationService,
            titleService,
            watchProvider,
            repositoryFactory,
            snackbarService,
            stagingOptions,
            updateStageOptions,
            logOptions,
            worktreeOptions
        );

        GitHistoryEvent commit = GitHistoryEvent
            .Builder()
            .ParseHash(new string('a', 40))
            .ParseDate(1613333029)
            .ParseAuthorName("user")
            .ParseAuthorEmail("user@example.com")
            .ParseSubject("test commit")
            .Build();

        var treeEvent = new GitTreeEvent(commit);
        viewModel.SelectedLogEntries.Add(treeEvent);

        var tcs = new TaskCompletionSource<SnackAction?>();
        _ = A.CallTo(() => repository.CherryPickAsync(A<IEnumerable<string>>._, null))
            .Throws(new InvalidOperationException("Merge conflict in file.txt"));

        _ = A.CallTo(() => snackbarService.ShowAsync(A<ISnackBuilder>._))
            .Invokes(() => tcs.SetResult(null!))
            .Returns(tcs.Task);

        // Act
        viewModel.CherryPickCommand.Execute(null);

        _ = await tcs.Task;

        // Assert
        _ = A.CallTo(() => snackbarService.ShowAsync(A<ISnackBuilder>._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public void IsWorktreesVisible_ShouldListWorktreesNewestFirst_WithUnknownDatesLast()
    {
        IOptionsMonitor<GitLogOptions> logOptions = A.Fake<IOptionsMonitor<GitLogOptions>>();
        _ = A.CallTo(() => worktreeOptions.CurrentValue).Returns(new WorktreeOptions());
        var viewModel = new GitLogViewModel(
            navigationService,
            titleService,
            watchProvider,
            repositoryFactory,
            snackbarService,
            stagingOptions,
            updateStageOptions,
            logOptions,
            worktreeOptions
        );

        GitObjectId hash = GitCommitId.FromHash(new string('a', 40));
        GitWorktree[] worktrees =
        [
            CreateWorktree("main", new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero)),
            CreateWorktree("missing", null),
            CreateWorktree("newest", new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero)),
            CreateWorktree("middle", new DateTimeOffset(2025, 6, 1, 0, 0, 0, TimeSpan.Zero)),
        ];
        _ = A.CallTo(() => repository.WorktreeListAsync()).Returns(worktrees.ToAsyncEnumerable());

        viewModel.IsWorktreesVisible = true;

        string[] names = viewModel
            .ActiveWorktrees.Cast<GitWorktreeViewModel>()
            .Select(w => w.Model.Branch.Name)
            .ToArray();
        Assert.That(names, Is.EqualTo(new[] { "newest", "middle", "main", "missing" }));

        GitWorktree CreateWorktree(string name, DateTimeOffset? created) =>
            new(
                DirectoryPath.Create($"c:\\worktrees\\{name}"),
                hash,
                GitBranchName.CreateLocal(name),
                created
            );
    }

    [Test]
    public async Task RenameBranchCommand_ShouldRenameBranch_WhenPromptIsConfirmed()
    {
        GitLogViewModel viewModel = CreateViewModel();
        GitBranchName branch = GitBranchName.CreateLocal("feature/old");
        GitBranchName newName = GitBranchName.CreateLocal("feature/new");
        INavigationService prompt = FakePromptReturning(newName);

        var tcs = new TaskCompletionSource<bool>();
        _ = A.CallTo(() => snackbarService.ShowSuccess(A<string>._))
            .Invokes(() => tcs.TrySetResult(true));

        viewModel.RenameBranchCommand.Execute(branch);
        prompt.Closed += Raise.With(EventArgs.Empty);
        _ = await tcs.Task.WaitAsync(TimeSpan.FromSeconds(5));

        _ = A.CallTo(() => repository.RenameBranchAsync(branch, newName))
            .MustHaveHappenedOnceExactly();
        _ = A.CallTo(() => snackbarService.ShowSuccess("Renamed branch feature/old to feature/new"))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public void RenameBranchCommand_ShouldNotRename_WhenPromptIsCancelled()
    {
        GitLogViewModel viewModel = CreateViewModel();
        GitBranchName branch = GitBranchName.CreateLocal("feature/old");
        INavigationService prompt = FakePromptReturning(null);

        viewModel.RenameBranchCommand.Execute(branch);
        prompt.Closed += Raise.With(EventArgs.Empty);

        A.CallTo(() => repository.RenameBranchAsync(A<GitBranchName>._, A<GitBranchName>._))
            .MustNotHaveHappened();
    }

    [Test]
    public async Task RenameBranchCommand_ShouldShowError_WhenRenameFails()
    {
        GitLogViewModel viewModel = CreateViewModel();
        GitBranchName branch = GitBranchName.CreateLocal("feature");
        GitBranchName newName = GitBranchName.CreateLocal("main");
        INavigationService prompt = FakePromptReturning(newName);
        var error = new InvalidOperationException("Could not rename branch: already exists");
        _ = A.CallTo(() => repository.RenameBranchAsync(branch, newName)).Throws(error);

        var tcs = new TaskCompletionSource<bool>();
        _ = A.CallTo(() =>
                snackbarService.ShowError(A<string>._, A<Exception>._, A<TimeSpan?>._)
            )
            .Invokes(() => tcs.TrySetResult(true));

        viewModel.RenameBranchCommand.Execute(branch);
        prompt.Closed += Raise.With(EventArgs.Empty);
        _ = await tcs.Task.WaitAsync(TimeSpan.FromSeconds(5));

        _ = A.CallTo(() => snackbarService.ShowError(error.Message, error, A<TimeSpan?>._))
            .MustHaveHappenedOnceExactly();
        A.CallTo(() => snackbarService.ShowSuccess(A<string>._)).MustNotHaveHappened();
    }

    [Test]
    public void RenameBranchCommand_ShouldNotExecute_ForRemoteBranch()
    {
        GitLogViewModel viewModel = CreateViewModel();
        var remote = GitBranchName.Create("refs/remotes/origin/main");

        Assert.That(viewModel.RenameBranchCommand.CanExecute(remote), Is.False);
        Assert.That(
            viewModel.RenameBranchCommand.CanExecute(GitBranchName.CreateLocal("main")),
            Is.True
        );
    }

    private GitLogViewModel CreateViewModel() =>
        new(
            navigationService,
            titleService,
            watchProvider,
            repositoryFactory,
            snackbarService,
            stagingOptions,
            updateStageOptions,
            A.Fake<IOptionsMonitor<GitLogOptions>>(),
            worktreeOptions
        );

    private INavigationService FakePromptReturning(GitBranchName? result)
    {
        INavigationService prompt = A.Fake<INavigationService>();
        _ = A.CallTo(() => prompt.GetDialogResult<GitBranchName>()).Returns(result);
        _ = A.CallTo(() =>
                navigationService.NavigateNewWindow(
                    typeof(TextPromptPage).FullName!,
                    A<object?>._,
                    A<NavigationOverrideOptions?>._
                )
            )
            .Returns(prompt);
        return prompt;
    }
}
