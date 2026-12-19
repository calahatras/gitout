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
    public async Task ToggleBranchFoldCommand_ShouldFoldAndUnfoldBranchCommits()
    {
        IOptionsMonitor<GitLogOptions> logOptions = A.Fake<IOptionsMonitor<GitLogOptions>>();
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

        GitHistoryEvent a = CreateCommit('a', 'b');
        GitHistoryEvent b = CreateCommit('b', 'c');
        GitHistoryEvent c = CreateCommit('c', null);
        a.Branches.Add(GitBranchName.Create("refs/heads/main"));
        var byId = new Dictionary<GitCommitId, GitHistoryEvent>
        {
            [a.Id] = a,
            [b.Id] = b,
            [c.Id] = c,
        };
        foreach (GitHistoryEvent commit in byId.Values)
        {
            commit.ResolveParents(byId);
        }
        _ = A.CallTo(() => repository.LogAsync(A<LogOptions>._))
            .Returns(Task.FromResult<IEnumerable<GitHistoryEvent>>([a, b, c]));
        _ = A.CallTo(() => repository.StatusAsync()).Returns(new GitStatusResult([]));

        var loaded = new TaskCompletionSource();
        viewModel.PropertyChanged += (sender, args) =>
        {
            if (args.PropertyName == nameof(GitLogViewModel.IsWorking) && !viewModel.IsWorking)
            {
                _ = loaded.TrySetResult();
            }
        };
        viewModel.RefreshStatusCommand.Execute(null);
        await loaded.Task.WaitAsync(TimeSpan.FromSeconds(5));

        GitTreeEvent tip = viewModel.Entries.SourceCollection.Cast<GitTreeEvent>().First();
        Assert.That(tip.CanFold, Is.True);

        viewModel.ToggleBranchFoldCommand.Execute(tip);

        GitTreeEvent[] folded = [.. viewModel.Entries.SourceCollection.Cast<GitTreeEvent>()];
        Assert.That(folded.Select(e => e.Event), Is.EqualTo(new[] { a, c }));
        Assert.That(folded[0].IsFolded, Is.True);

        viewModel.ToggleBranchFoldCommand.Execute(folded[0]);

        GitTreeEvent[] unfolded = [.. viewModel.Entries.SourceCollection.Cast<GitTreeEvent>()];
        Assert.That(unfolded.Select(e => e.Event), Is.EqualTo(new[] { a, b, c }));
        Assert.That(unfolded[0].IsFolded, Is.False);
    }

    private static GitHistoryEvent CreateCommit(char id, char? parent) =>
        GitHistoryEvent
            .Builder()
            .ParseHash(new string(id, 40) + (parent is char p ? new string(p, 40) : string.Empty))
            .ParseDate(1613333029)
            .ParseAuthorName("user")
            .ParseAuthorEmail("user@example.com")
            .ParseSubject($"commit {id}")
            .Build();
}
