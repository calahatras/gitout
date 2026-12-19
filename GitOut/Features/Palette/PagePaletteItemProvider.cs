using System.Collections.Generic;
using GitOut.Features.Git;
using GitOut.Features.Git.Log;
using GitOut.Features.Git.RepositoryList;
using GitOut.Features.Git.Stage;
using GitOut.Features.Navigation;

namespace GitOut.Features.Palette;

public sealed class PagePaletteItemProvider(INavigationService navigation) : IPaletteItemProvider
{
    private static readonly string RepositoryListPageName = typeof(RepositoryListPage).FullName!;
    private static readonly string LogPageName = typeof(GitLogPage).FullName!;
    private static readonly string StagePageName = typeof(GitStagePage).FullName!;

    public IEnumerable<PaletteItem> GetItems(PaletteContext context)
    {
        if (context.CurrentRepository is { } repository)
        {
            foreach (
                PaletteItem page in RepositoryPages(navigation, repository, context.CurrentPage)
            )
            {
                yield return page;
            }
        }
        if (context.CurrentPage != RepositoryListPageName)
        {
            yield return Page(
                navigation,
                "Repositories",
                RepositoryListPageName,
                null,
                "workspaces"
            );
        }
        // Settings is not listed here: the shell's OpenSettingsCommand is marked
        // [PaletteCommand(Kind = Page)], so its row carries the Ctrl+P key binding.
    }

    public static IEnumerable<PaletteItem> RepositoryPages(
        INavigationService navigation,
        IGitRepository repository,
        string? currentPage = null
    )
    {
        if (currentPage != LogPageName)
        {
            yield return Page(
                navigation,
                "Log",
                LogPageName,
                GitLogPageOptions.OpenRepository(repository),
                "history commits",
                repository.Name
            );
        }
        if (currentPage != StagePageName)
        {
            yield return Page(
                navigation,
                "Stage",
                StagePageName,
                GitStagePageOptions.Stage(repository),
                "index commit changes",
                repository.Name
            );
        }
    }

    private static PaletteItem Page(
        INavigationService navigation,
        string title,
        string pageName,
        object? options,
        string keywords,
        string? detail = null
    ) =>
        PaletteItem.Run(
            PaletteItemKind.Page,
            title,
            // NavigateLocalCommand opens a new window when Ctrl is held, so Ctrl+Enter in the
            // palette does the same as Ctrl+click on a repository in the list.
            new PaletteAction(
                new NavigateLocalCommand<object>(
                    navigation,
                    pageName,
                    options is null ? null : _ => options
                )
            ),
            detail,
            keywords
        );
}
