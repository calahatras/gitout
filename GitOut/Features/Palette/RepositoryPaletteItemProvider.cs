using System;
using System.Collections.Generic;
using System.Linq;
using GitOut.Features.Git;
using GitOut.Features.Git.Storage;
using GitOut.Features.Navigation;

namespace GitOut.Features.Palette;

public sealed class RepositoryPaletteItemProvider(
    IGitRepositoryStorage storage,
    INavigationService navigation
) : IPaletteItemProvider
{
    public IEnumerable<PaletteItem> GetItems(PaletteContext context) =>
        CurrentRepositories()
            .OrderBy(repository => repository.Name, StringComparer.OrdinalIgnoreCase)
            .Select(repository =>
                PaletteItem.WithChildren(
                    PaletteItemKind.Repository,
                    repository.Name,
                    () => [.. PagePaletteItemProvider.RepositoryPages(navigation, repository)],
                    // The working directory tells apart worktrees and clones with the same folder name.
                    detail: repository.WorkingDirectory.Directory
                )
            );

    private List<IGitRepository> CurrentRepositories()
    {
        // The storage replays its latest list synchronously on subscribe.
        IEnumerable<IGitRepository> latest = [];
        using IDisposable subscription = storage.Repositories.Subscribe(list => latest = list);
        return [.. latest];
    }
}
