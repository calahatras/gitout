using System.Collections.Generic;
using System.Linq;
using FakeItEasy;
using GitOut.Features.IO;
using NUnit.Framework;

namespace GitOut.Features.Git.Files;

public class IGitDirectoryEntryViewModelTest
{
    [Test]
    public void CompareItemsShouldOrderFilesByFullPath()
    {
        List<IGitFileEntryViewModel> files =
        [
            CreateFile("c:/repo/b/a.txt", "a.txt"),
            CreateFile("c:/repo/a/z.txt", "z.txt"),
            CreateFile("c:/repo/a/a.txt", "a.txt"),
        ];

        files.Sort(IGitDirectoryEntryViewModel.CompareItems);

        Assert.That(
            files.Select(f => f.FullPath),
            Is.EqualTo(new[] { "c:/repo/a/a.txt", "c:/repo/a/z.txt", "c:/repo/b/a.txt" })
        );
    }

    [Test]
    public void CompareItemsShouldOrderDirectoriesByFullPath()
    {
        List<IGitFileEntryViewModel> directories =
        [
            CreateDirectory(@"c:\repo\b\sub", "sub"),
            CreateDirectory(@"c:\repo\a\sub", "sub"),
        ];

        directories.Sort(IGitDirectoryEntryViewModel.CompareItems);

        Assert.That(
            directories.Select(f => f.FullPath),
            Is.EqualTo(new[] { @"c:\repo\a\sub", @"c:\repo\b\sub" })
        );
    }

    [Test]
    public void CompareItemsShouldOrderDirectoriesBeforeFiles()
    {
        List<IGitFileEntryViewModel> items =
        [
            CreateFile("c:/repo/a.txt", "a.txt"),
            CreateDirectory(@"c:\repo\z", "z"),
        ];

        items.Sort(IGitDirectoryEntryViewModel.CompareItems);

        Assert.That(items[0], Is.InstanceOf<IGitDirectoryEntryViewModel>());
    }

    [Test]
    public void CompareItemsShouldIgnoreCase()
    {
        IGitFileEntryViewModel lower = CreateFile("c:/repo/a/file.txt", "file.txt");
        IGitFileEntryViewModel upper = CreateFile("c:/repo/A/FILE.txt", "FILE.txt");

        Assert.That(IGitDirectoryEntryViewModel.CompareItems(lower, upper), Is.Zero);
    }

    private static IGitFileEntryViewModel CreateFile(string fullPath, string fileName)
    {
        IGitFileEntryViewModel file = A.Fake<IGitFileEntryViewModel>();
        _ = A.CallTo(() => file.FullPath).Returns(fullPath);
        _ = A.CallTo(() => file.FileName).Returns(FileName.Create(fileName));
        return file;
    }

    private static IGitDirectoryEntryViewModel CreateDirectory(string fullPath, string fileName)
    {
        IGitDirectoryEntryViewModel directory = A.Fake<IGitDirectoryEntryViewModel>();
        _ = A.CallTo(() => directory.FullPath).Returns(fullPath);
        _ = A.CallTo(() => directory.FileName).Returns(FileName.Create(fileName));
        return directory;
    }
}
