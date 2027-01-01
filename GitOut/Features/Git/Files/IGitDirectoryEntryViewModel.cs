using System;
using System.Collections.Generic;

namespace GitOut.Features.Git.Files;

public interface IGitDirectoryEntryViewModel
    : IReadOnlyCollection<IGitFileEntryViewModel>,
        IGitFileEntryViewModel
{
    bool IsExpanded { get; set; }

    static int CompareItems(IGitFileEntryViewModel a, IGitFileEntryViewModel b) =>
        (a, b) switch
        {
            (IGitDirectoryEntryViewModel, not IGitDirectoryEntryViewModel) => -1,
            (not IGitDirectoryEntryViewModel, IGitDirectoryEntryViewModel) => 1,
            _ => string.Compare(a.FullPath, b.FullPath, StringComparison.CurrentCultureIgnoreCase),
        };
}
