using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using FakeItEasy;
using NUnit.Framework;

namespace GitOut.Features.Palette;

public class CommandPaletteViewModelTest
{
    private static readonly PaletteContext EmptyContext = new(null, null, null, null, [], null);

    [Test]
    public void OpenShouldListEveryProviderAndSelectFirstRow()
    {
        CommandPaletteViewModel palette = Create(out _, out _);

        palette.Open(EmptyContext);

        Assert.That(palette.IsOpen, Is.True);
        Assert.That(
            palette.Items.Select(i => i.Title),
            Is.EqualTo(new[] { "Settings", "gitout", "Fetch remotes" })
        );
        Assert.That(palette.SelectedItem?.Title, Is.EqualTo("Settings"));
    }

    [Test]
    public void QueryShouldFilterAndSelectBestMatch()
    {
        CommandPaletteViewModel palette = Create(out _, out _);
        palette.Open(EmptyContext);

        palette.Query = "fetch";

        Assert.That(palette.Items.Select(i => i.Title), Is.EqualTo(new[] { "Fetch remotes" }));
        Assert.That(palette.SelectedItem?.Title, Is.EqualTo("Fetch remotes"));
    }

    [TestCase(1, "gitout")]
    [TestCase(-1, "Fetch remotes")]
    [TestCase(3, "Settings")]
    public void MoveSelectionShouldWrap(int delta, string expected)
    {
        CommandPaletteViewModel palette = Create(out _, out _);
        palette.Open(EmptyContext);

        palette.MoveSelection(delta);

        Assert.That(palette.SelectedItem?.Title, Is.EqualTo(expected));
    }

    [TestCase(0, 1, 8)]
    [TestCase(8, 1, 16)]
    [TestCase(15, 1, 19)]
    [TestCase(19, 1, 19)]
    [TestCase(12, -1, 4)]
    [TestCase(5, -1, 0)]
    public void MovePageShouldJumpEightRowsAndStopAtEnds(int start, int pages, int expected)
    {
        PaletteItem[] items =
        [
            .. Enumerable
                .Range(0, 20)
                .Select(i =>
                    PaletteItem.Run(
                        PaletteItemKind.Command,
                        $"Command {i}",
                        new PaletteAction(Runnable())
                    )
                ),
        ];
        CommandPaletteViewModel palette = new([Provider(items)]) { Dispatch = action => action() };
        palette.Open(EmptyContext);
        palette.SelectedItem = items[start];

        palette.MovePage(pages);

        Assert.That(palette.SelectedItem, Is.SameAs(items[expected]));
    }

    [Test]
    public void RunningRepositoryShouldOpenSubMenuWithFirstChildSelected()
    {
        CommandPaletteViewModel palette = Create(out _, out _);
        palette.Open(EmptyContext);
        palette.Query = "git";

        palette.RunSelectedCommand.Execute(null);

        Assert.That(palette.IsOpen, Is.True);
        Assert.That(palette.Breadcrumb, Is.EqualTo("gitout"));
        Assert.That(palette.Query, Is.Empty);
        Assert.That(palette.Items.Select(i => i.Title), Is.EqualTo(new[] { "Log", "Stage" }));
        Assert.That(palette.SelectedItem?.Title, Is.EqualTo("Log"));
    }

    [Test]
    public void BackShouldReturnToTopLevelWithQueryRestored()
    {
        CommandPaletteViewModel palette = Create(out _, out _);
        palette.Open(EmptyContext);
        palette.Query = "git";
        palette.RunSelectedCommand.Execute(null);

        palette.BackCommand.Execute(null);

        Assert.That(palette.IsOpen, Is.True);
        Assert.That(palette.Breadcrumb, Is.Null);
        Assert.That(palette.Query, Is.EqualTo("git"));
        Assert.That(palette.SelectedItem?.Title, Is.EqualTo("gitout"));
    }

    [Test]
    public void BackAtTopLevelShouldClose()
    {
        CommandPaletteViewModel palette = Create(out _, out _);
        palette.Open(EmptyContext);

        palette.BackCommand.Execute(null);

        Assert.That(palette.IsOpen, Is.False);
    }

    [Test]
    public void RunShouldCloseBeforeExecuting()
    {
        CommandPaletteViewModel palette = Create(out ICommand fetch, out _);
        bool? openWhenExecuted = null;
        _ = A.CallTo(() => fetch.Execute(A<object?>._))
            .Invokes(() => openWhenExecuted = palette.IsOpen);
        palette.Open(EmptyContext);
        palette.Query = "fetch";

        palette.RunSelectedCommand.Execute(null);

        Assert.That(openWhenExecuted, Is.False);
    }

    [Test]
    public void RunShouldRecheckCanExecute()
    {
        CommandPaletteViewModel palette = Create(out ICommand fetch, out _);
        palette.Open(EmptyContext);
        palette.Query = "fetch";
        _ = A.CallTo(() => fetch.CanExecute(A<object?>._)).Returns(false);

        palette.RunSelectedCommand.Execute(null);

        A.CallTo(() => fetch.Execute(A<object?>._)).MustNotHaveHappened();
    }

    [Test]
    public void RunningSubMenuChildShouldExecuteItsAction()
    {
        CommandPaletteViewModel palette = Create(out _, out ICommand log);
        palette.Open(EmptyContext);
        palette.Query = "git";
        palette.RunSelectedCommand.Execute(null);

        palette.RunSelectedCommand.Execute(null);

        A.CallTo(() => log.Execute(A<object?>._)).MustHaveHappenedOnceExactly();
        Assert.That(palette.IsOpen, Is.False);
    }

    [Test]
    public void ReopenShouldStartAtTopLevelWithEmptyQuery()
    {
        CommandPaletteViewModel palette = Create(out _, out _);
        palette.Open(EmptyContext);
        palette.Query = "git";
        palette.RunSelectedCommand.Execute(null);
        palette.CloseCommand.Execute(null);

        palette.Open(EmptyContext);

        Assert.That(palette.Breadcrumb, Is.Null);
        Assert.That(palette.Query, Is.Empty);
        Assert.That(palette.Items, Has.Count.EqualTo(3));
    }

    private static CommandPaletteViewModel Create(out ICommand fetch, out ICommand log)
    {
        fetch = Runnable();
        log = Runnable();
        ICommand logCommand = log;
        PaletteItem[] children =
        [
            PaletteItem.Run(PaletteItemKind.Page, "Log", new PaletteAction(logCommand)),
            PaletteItem.Run(PaletteItemKind.Page, "Stage", new PaletteAction(Runnable())),
        ];
        IPaletteItemProvider pages = Provider(
            PaletteItem.Run(PaletteItemKind.Page, "Settings", new PaletteAction(Runnable()))
        );
        IPaletteItemProvider repositories = Provider(
            PaletteItem.WithChildren(PaletteItemKind.Repository, "gitout", () => children)
        );
        IPaletteItemProvider commands = Provider(
            PaletteItem.Run(PaletteItemKind.Command, "Fetch remotes", new PaletteAction(fetch))
        );
        return new CommandPaletteViewModel([pages, repositories, commands])
        {
            Dispatch = action => action(),
        };
    }

    private static IPaletteItemProvider Provider(params PaletteItem[] items)
    {
        IPaletteItemProvider provider = A.Fake<IPaletteItemProvider>();
        _ = A.CallTo(() => provider.GetItems(A<PaletteContext>._)).Returns(items);
        return provider;
    }

    private static ICommand Runnable()
    {
        ICommand command = A.Fake<ICommand>();
        _ = A.CallTo(() => command.CanExecute(A<object?>._)).Returns(true);
        return command;
    }
}
