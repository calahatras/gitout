using System;
using System.IO;
using GitOut.Features.IO;
using NUnit.Framework;

namespace GitOut.Features.Git.Worktree;

public class GitWorktreeLocationTest
{
    [Test]
    public void ReadShouldExistWhenFolderIsOnDisk()
    {
        var path = DirectoryPath.Create(Path.GetTempPath());

        var location = GitWorktreeLocation.Read(path);

        Assert.That(location, Is.EqualTo(new GitWorktreeLocation(path, true)));
    }

    [Test]
    public void ReadShouldNotExistWhenFolderIsMissing()
    {
        var path = DirectoryPath.Create(
            Path.Combine(Path.GetTempPath(), $"gitout-missing-{Guid.NewGuid():N}")
        );

        var location = GitWorktreeLocation.Read(path);

        Assert.That(location, Is.EqualTo(new GitWorktreeLocation(path, false)));
    }
}
