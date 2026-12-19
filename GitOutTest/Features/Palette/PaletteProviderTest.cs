using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Subjects;
using System.Threading;
using System.Windows.Controls;
using System.Windows.Input;
using FakeItEasy;
using GitOut.Features.Git;
using GitOut.Features.Git.Log;
using GitOut.Features.Git.Stage;
using GitOut.Features.Git.Storage;
using GitOut.Features.Input;
using GitOut.Features.IO;
using GitOut.Features.Navigation;
using GitOut.Features.Settings;
using NUnit.Framework;

namespace GitOut.Features.Palette;

public class PaletteProviderTest
{
    private static readonly string LogPage = typeof(GitLogPage).FullName!;
    private static readonly string StagePage = typeof(GitStagePage).FullName!;
    private static readonly string SettingsPageName = typeof(SettingsPage).FullName!;

    [Test]
    public void PageProviderShouldHideLogAndStageWithoutRepository()
    {
        var provider = new PagePaletteItemProvider(A.Fake<INavigationService>());

        IEnumerable<PaletteItem> items = provider.GetItems(Context(currentPage: SettingsPageName));

        Assert.That(items.Select(i => i.Title), Is.EqualTo(new[] { "Repositories" }));
        Assert.That(items.Select(i => i.Kind), Is.All.EqualTo(PaletteItemKind.Page));
    }

    [Test]
    public void PageProviderShouldLeaveOutCurrentPage()
    {
        var provider = new PagePaletteItemProvider(A.Fake<INavigationService>());

        IEnumerable<PaletteItem> items = provider.GetItems(
            Context(currentPage: LogPage, repository: Repository("gitout"))
        );

        Assert.That(items.Select(i => i.Title), Is.EqualTo(new[] { "Stage", "Repositories" }));
    }

    [Test]
    [Apartment(ApartmentState.STA)]
    public void RunningStagePageShouldNavigateWithRepositoryOptions()
    {
        INavigationService navigation = A.Fake<INavigationService>();
        IGitRepository repository = Repository("gitout");
        var provider = new PagePaletteItemProvider(navigation);

        PaletteItem stage = provider
            .GetItems(Context(currentPage: LogPage, repository: repository))
            .Single(i => i.Title == "Stage");
        stage.Action!.Execute();

        _ = A.CallTo(() =>
                navigation.Navigate(
                    StagePage,
                    A<object?>.That.Matches(o => IsStageOptionsFor(o, repository))
                )
            )
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public void RepositoryItemShouldOpenLogAndStageChildren()
    {
        IGitRepositoryStorage storage = A.Fake<IGitRepositoryStorage>();
        _ = A.CallTo(() => storage.Repositories)
            .Returns(
                new BehaviorSubject<IEnumerable<IGitRepository>>([
                    Repository("zeta"),
                    Repository("alpha"),
                ])
            );
        var provider = new RepositoryPaletteItemProvider(storage, A.Fake<INavigationService>());

        var items = provider.GetItems(Context()).ToList();

        Assert.That(items.Select(i => i.Title), Is.EqualTo(new[] { "alpha", "zeta" }));
        Assert.That(items[0].Kind, Is.EqualTo(PaletteItemKind.Repository));
        Assert.That(items[0].HasChildren, Is.True);
        Assert.That(items[0].Detail, Is.EqualTo(@"C:\src\alpha"));
        Assert.That(
            items[0].GetChildren().Select(i => i.Title),
            Is.EqualTo(new[] { "Log", "Stage" })
        );
    }

    [Test]
    [Apartment(ApartmentState.STA)]
    public void RunningRepositoryLogChildShouldNavigateWithRepositoryOptions()
    {
        INavigationService navigation = A.Fake<INavigationService>();
        IGitRepository repository = Repository("gitout");
        IGitRepositoryStorage storage = A.Fake<IGitRepositoryStorage>();
        _ = A.CallTo(() => storage.Repositories)
            .Returns(new BehaviorSubject<IEnumerable<IGitRepository>>([repository]));
        var provider = new RepositoryPaletteItemProvider(storage, navigation);

        provider.GetItems(Context()).Single().GetChildren()[0].Action!.Execute();

        _ = A.CallTo(() =>
                navigation.Navigate(
                    LogPage,
                    A<object?>.That.Matches(o => IsLogOptionsFor(o, repository))
                )
            )
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public void CommandProviderShouldListOnlySafeAnnotatedCommandsPageFirst()
    {
        var page = new PageViewModel();
        var shell = new ShellViewModel();
        var provider = new ViewModelCommandPaletteItemProvider();

        var items = provider.GetItems(Context(page: page, shell: shell)).ToList();

        Assert.That(
            items.Select(i => i.Title),
            Is.EqualTo(new[] { "Fetch remotes", "Open settings" })
        );
        Assert.That(
            items.Select(i => i.Kind),
            Is.EqualTo(new[] { PaletteItemKind.Command, PaletteItemKind.Page })
        );
        Assert.That(items[0].Keywords, Is.EqualTo("pull"));
    }

    [Test]
    public void CommandProviderShouldSkipCommandsThatCannotExecute()
    {
        var page = new PageViewModel();
        _ = A.CallTo(() => page.Fetch.CanExecute(A<object?>._)).Returns(false);
        var provider = new ViewModelCommandPaletteItemProvider();

        IEnumerable<PaletteItem> items = provider.GetItems(Context(page: page));

        Assert.That(items, Is.Empty);
    }

    [Test]
    [Apartment(ApartmentState.STA)]
    public void CommandProviderShouldUseKeyBindingParameterAndGesture()
    {
        var page = new PageViewModel();
        var owner = new UserControl();
        var binding = new KeyBinding(page.Fetch, Key.F, ModifierKeys.Control | ModifierKeys.Shift)
        {
            CommandParameter = "origin",
        };
        var second = new KeyBinding(page.Fetch, Key.F5, ModifierKeys.None);
        var provider = new ViewModelCommandPaletteItemProvider();

        PaletteItem item = provider
            .GetItems(
                Context(
                    page: page,
                    bindings:
                    [
                        new CollectedKeyBinding(binding, owner, null, "Other"),
                        new CollectedKeyBinding(second, owner, null, "Other"),
                    ]
                )
            )
            .Single();

        Assert.That(item.Action!.Parameter, Is.EqualTo("origin"));
        Assert.That(
            item.Shortcuts,
            Is.EqualTo(
                new[]
                {
                    new KeyStroke(Key.F, ModifierKeys.Control | ModifierKeys.Shift),
                    new KeyStroke(Key.F5),
                }
            )
        );
        Assert.That(item.ShortcutBadges, Is.EqualTo(new[] { "Ctrl", "Shift", "F" }));
    }

    [Test]
    public void CommandProviderShouldLeaveOutCommandsWithoutShortcut()
    {
        var page = new PageViewModel();
        var provider = new ViewModelCommandPaletteItemProvider();

        PaletteItem item = provider.GetItems(Context(page: page)).Single();

        Assert.That(item.Shortcuts, Is.Empty);
        Assert.That(item.ShortcutBadges, Is.Empty);
        Assert.That(item.Action!.Parameter, Is.Null);
    }

    private static PaletteContext Context(
        string? currentPage = null,
        IGitRepository? repository = null,
        object? page = null,
        object? shell = null,
        IReadOnlyList<CollectedKeyBinding>? bindings = null
    ) => new(shell, page, currentPage, repository, bindings ?? [], null);

    // Pattern matching is not allowed inside the expression trees FakeItEasy matchers take.
    private static bool IsStageOptionsFor(object? options, IGitRepository repository) =>
        options is GitStagePageOptions stage && stage.Repository == repository;

    private static bool IsLogOptionsFor(object? options, IGitRepository repository) =>
        options is GitLogPageOptions log && log.Repository == repository;

    private static IGitRepository Repository(string name)
    {
        IGitRepository repository = A.Fake<IGitRepository>();
        _ = A.CallTo(() => repository.Name).Returns(name);
        _ = A.CallTo(() => repository.WorkingDirectory)
            .Returns(DirectoryPath.Create($@"C:\src\{name}"));
        return repository;
    }

    public sealed class PageViewModel
    {
        public PageViewModel()
        {
            _ = A.CallTo(() => Fetch.CanExecute(A<object?>._)).Returns(true);
            _ = A.CallTo(() => Drop.CanExecute(A<object?>._)).Returns(true);
        }

        [PaletteCommand("Fetch remotes", Keywords = "pull")]
        public ICommand Fetch { get; } = A.Fake<ICommand>();

        [PaletteCommand("Drop stash", Effect = CommandEffect.Destructive)]
        public ICommand Drop { get; } = A.Fake<ICommand>();

        public ICommand Unannotated { get; } = A.Fake<ICommand>();
    }

    public sealed class ShellViewModel
    {
        public ShellViewModel() =>
            _ = A.CallTo(() => OpenSettings.CanExecute(A<object?>._)).Returns(true);

        [PaletteCommand("Open settings", Kind = PaletteItemKind.Page)]
        public ICommand OpenSettings { get; } = A.Fake<ICommand>();
    }
}
