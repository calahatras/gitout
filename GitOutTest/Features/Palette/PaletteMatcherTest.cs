using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using FakeItEasy;
using GitOut.Features.Input;
using NUnit.Framework;

namespace GitOut.Features.Palette;

public class PaletteMatcherTest
{
    [TestCase("stash", new[] { "Create stash" })]
    [TestCase("STASH", new[] { "Create stash" })]
    [TestCase("create stash", new[] { "Create stash" })]
    [TestCase("stash create", new[] { "Create stash" })]
    [TestCase("stash fetch", new string[0])]
    public void MatchShouldRequireEveryTermIgnoringCase(string query, string[] expected)
    {
        IReadOnlyList<PaletteItem> items = [Command("Create stash"), Command("Fetch remotes")];

        IReadOnlyList<PaletteItem> result = PaletteMatcher.Filter(items, query);

        Assert.That(result.Select(i => i.Title), Is.EqualTo(expected));
    }

    [Test]
    public void MatchShouldSearchDetailAndKeywords()
    {
        IReadOnlyList<PaletteItem> items =
        [
            PaletteItem.WithChildren(
                PaletteItemKind.Repository,
                "gitout",
                () => [],
                detail: @"C:\src\gitout"
            ),
            Command("Fetch remotes", keywords: "pull download"),
            Command("Refresh status"),
        ];

        Assert.That(
            PaletteMatcher.Filter(items, "src").Select(i => i.Title),
            Is.EqualTo(new[] { "gitout" })
        );
        Assert.That(
            PaletteMatcher.Filter(items, "pull").Select(i => i.Title),
            Is.EqualTo(new[] { "Fetch remotes" })
        );
    }

    [Test]
    public void RankShouldPreferTitlePrefixThenWordStart()
    {
        IReadOnlyList<PaletteItem> items =
        [
            Command("Restash all"),
            Command("Create stash"),
            Page("Stage"),
        ];

        IReadOnlyList<PaletteItem> result = PaletteMatcher.Filter(items, "sta");

        Assert.That(
            result.Select(i => i.Title),
            Is.EqualTo(new[] { "Stage", "Create stash", "Restash all" })
        );
    }

    [Test]
    public void EmptyQueryShouldKeepKindOrderThenProviderOrder()
    {
        IReadOnlyList<PaletteItem> items =
        [
            Command("Zoom"),
            Command("Add repository"),
            PaletteItem.WithChildren(PaletteItemKind.Repository, "gitout", () => []),
            Page("Settings"),
            Page("Repositories"),
        ];

        IReadOnlyList<PaletteItem> result = PaletteMatcher.Filter(items, "  ");

        Assert.That(
            result.Select(i => i.Title),
            Is.EqualTo(new[] { "Settings", "Repositories", "gitout", "Zoom", "Add repository" })
        );
    }

    [Test]
    public void FilterShouldKeepKindsTogetherWithBestGroupFirst()
    {
        IReadOnlyList<PaletteItem> items =
        [
            Page("Restage"),
            Command("Stash index"),
            Command("Restash all"),
            Page("Stage"),
        ];

        IReadOnlyList<PaletteItem> result = PaletteMatcher.Filter(items, "sta");

        Assert.That(
            result.Select(i => i.Title),
            Is.EqualTo(new[] { "Stage", "Restage", "Stash index", "Restash all" })
        );
    }

    [Test]
    public void GroupPositionShouldMarkWhereEachKindStarts()
    {
        PaletteItem stage = Page("Stage");
        PaletteItem settings = Page("Settings");
        PaletteItem stash = Command("Create stash");
        IReadOnlyList<PaletteItem> items = [stage, settings, stash];

        Assert.That(
            items.Select(item => PaletteGroups.Position(items, item)),
            Is.EqualTo(
                new[]
                {
                    GroupPosition.FirstOfFirstGroup,
                    GroupPosition.Inside,
                    GroupPosition.FirstOfLaterGroup,
                }
            )
        );
        Assert.That(
            PaletteGroups.Position(items, Page("Missing")),
            Is.EqualTo(GroupPosition.Inside)
        );
    }

    [TestCase(PaletteItemKind.Page, "Pages")]
    [TestCase(PaletteItemKind.Repository, "Repositories")]
    [TestCase(PaletteItemKind.Command, "Commands")]
    public void HeaderShouldNameEachKind(PaletteItemKind kind, string expected)
    {
        Assert.That(PaletteGroups.Header(kind), Is.EqualTo(expected));
    }

    [Test]
    public void ItemShouldExposeBadgesOfFirstShortcut()
    {
        PaletteItem item = PaletteItem.Run(
            PaletteItemKind.Command,
            "Commit",
            new PaletteAction(A.Fake<ICommand>()),
            shortcuts: [new KeyStroke(Key.Return, ModifierKeys.Shift), new KeyStroke(Key.F5)]
        );

        Assert.That(item.ShortcutBadges, Is.EqualTo(new[] { "Shift", "Enter" }));
    }

    [Test]
    public void ItemShouldRequireTitle()
    {
        Assert.That(
            () =>
                PaletteItem.Run(
                    PaletteItemKind.Command,
                    " ",
                    new PaletteAction(A.Fake<ICommand>())
                ),
            Throws.ArgumentException
        );
    }

    private static PaletteItem Command(string title, string? keywords = null) =>
        PaletteItem.Run(
            PaletteItemKind.Command,
            title,
            new PaletteAction(A.Fake<ICommand>()),
            keywords: keywords
        );

    private static PaletteItem Page(string title) =>
        PaletteItem.Run(PaletteItemKind.Page, title, new PaletteAction(A.Fake<ICommand>()));
}
