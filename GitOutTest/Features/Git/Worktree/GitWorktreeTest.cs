using System;
using System.IO;
using GitOut.Features.IO;
using NUnit.Framework;

namespace GitOut.Features.Git.Worktree;

public class GitWorktreeTest
{
    private string root = string.Empty;

    [SetUp]
    public void Setup()
    {
        root = Path.Combine(Path.GetTempPath(), $"gitout-worktree-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(root);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, true);
        }
    }

    [Test]
    public void ReadCreatedDateShouldUseGitFileOfLinkedWorktree()
    {
        var created = new DateTime(2025, 4, 5, 6, 7, 8, DateTimeKind.Utc);
        string gitFile = Path.Combine(root, ".git");
        File.WriteAllText(gitFile, "gitdir: c:/repo/.git/worktrees/name");
        File.SetCreationTimeUtc(gitFile, created);

        DateTimeOffset? result = GitWorktree.ReadCreatedDate(DirectoryPath.Create(root));

        Assert.That(result, Is.EqualTo(new DateTimeOffset(created)));
    }

    [Test]
    public void ReadCreatedDateShouldUseGitDirectoryOfMainWorktree()
    {
        var created = new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        string gitDirectory = Path.Combine(root, ".git");
        _ = Directory.CreateDirectory(gitDirectory);
        Directory.SetCreationTimeUtc(gitDirectory, created);

        DateTimeOffset? result = GitWorktree.ReadCreatedDate(DirectoryPath.Create(root));

        Assert.That(result, Is.EqualTo(new DateTimeOffset(created)));
    }

    [Test]
    public void ReadCreatedDateShouldReturnNullWhenWorktreeIsMissing()
    {
        DateTimeOffset? result = GitWorktree.ReadCreatedDate(
            DirectoryPath.Create(Path.Combine(root, "missing"))
        );

        Assert.That(result, Is.Null);
    }
}
