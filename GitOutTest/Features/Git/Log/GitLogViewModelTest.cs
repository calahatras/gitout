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
    public void NavigateToBranchWorktreeCommandShouldOpenLogPageOfWorktree()
    {
        GitLogViewModel viewModel = CreateViewModel();
        var worktreePath = DirectoryPath.Create("C:/repo-feature");
        IGitRepository worktreeRepository = A.Fake<IGitRepository>();
        _ = A.CallTo(() => repositoryFactory.Create(worktreePath)).Returns(worktreeRepository);
        var branch = new BranchNameViewModel(
            GitBranchName.Create(
                "refs/heads/feature",
                worktree: new GitWorktreeLocation(worktreePath, true)
            ),
            repository,
            A.Fake<IGitRepositoryNotifier>(),
            snackbarService
        );

        Assert.That(viewModel.NavigateToBranchWorktreeCommand.CanExecute(branch), Is.True);
        viewModel.NavigateToBranchWorktreeCommand.Execute(branch);

        _ = A.CallTo(() =>
                navigationService.Navigate(
                    typeof(GitLogPage).FullName!,
                    A<GitLogPageOptions>.That.Matches(o => o.Repository == worktreeRepository)
                )
            )
            .MustHaveHappenedOnceExactly();
        _ = A.CallTo(() => snackbarService.ShowSuccess("Switched to worktree feature"))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public void NavigateToBranchWorktreeCommandShouldNotExecuteForBranchWithoutWorktree()
    {
        GitLogViewModel viewModel = CreateViewModel();
        var branch = new BranchNameViewModel(
            GitBranchName.Create("refs/heads/feature"),
            repository,
            A.Fake<IGitRepositoryNotifier>(),
            snackbarService
        );

        Assert.That(viewModel.NavigateToBranchWorktreeCommand.CanExecute(branch), Is.False);
        viewModel.NavigateToBranchWorktreeCommand.Execute(branch);

        A.CallTo(() => navigationService.Navigate(A<string>._, A<object?>._)).MustNotHaveHappened();
    }

    [Test]
    public void NavigateToBranchWorktreeCommandShouldNotExecuteWhenWorktreeFolderIsMissing()
    {
        GitLogViewModel viewModel = CreateViewModel();
        var branch = new BranchNameViewModel(
            GitBranchName.Create(
                "refs/heads/feature",
                worktree: new GitWorktreeLocation(DirectoryPath.Create("C:/repo-feature"), false)
            ),
            repository,
            A.Fake<IGitRepositoryNotifier>(),
            snackbarService
        );

        Assert.That(viewModel.NavigateToBranchWorktreeCommand.CanExecute(branch), Is.False);
        Assert.That(branch.CopyWorktreePathCommand.CanExecute(null), Is.True);
    }

    [Test]
    public void SwitchWorktreeCommandShouldShowErrorWhenWorktreeFolderIsMissing()
    {
        GitLogViewModel viewModel = CreateViewModel();
        var error = new ArgumentException("The directory name does not exist.");
        _ = A.CallTo(() => navigationService.Navigate(A<string>._, A<object?>._)).Throws(error);

        viewModel.SwitchWorktreeCommand.Execute(
            new GitWorktree(
                DirectoryPath.Create("C:/repo-feature"),
                GitCommitId.FromHash(new string('a', 40)),
                GitBranchName.CreateLocal("feature")
            )
        );

        _ = A.CallTo(() =>
                snackbarService.ShowError("Could not switch to worktree", error, A<TimeSpan?>._)
            )
            .MustHaveHappenedOnceExactly();
        A.CallTo(() => snackbarService.ShowSuccess(A<string>._)).MustNotHaveHappened();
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
}
