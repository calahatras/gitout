using NUnit.Framework;

namespace GitOut.Features.IO;

public class DirectoryPathTest
{
    [TestCase("C:/repo", @"C:\repo")]
    [TestCase("C:/repo/", @"C:\repo")]
    [TestCase(@"c:\Repo", @"C:\repo\")]
    [TestCase("C:/repo/sub/..", @"C:\repo")]
    public void IsSameDirectoryShouldMatchEquivalentPaths(string first, string second)
    {
        bool isSame = DirectoryPath.Create(first).IsSameDirectory(DirectoryPath.Create(second));
        Assert.That(isSame, Is.True);
    }

    [TestCase("C:/repo", @"C:\repo-feature")]
    [TestCase("C:/repo", @"C:\repo\sub")]
    [TestCase("C:/repo", @"D:\repo")]
    public void IsSameDirectoryShouldNotMatchDifferentPaths(string first, string second)
    {
        bool isSame = DirectoryPath.Create(first).IsSameDirectory(DirectoryPath.Create(second));
        Assert.That(isSame, Is.False);
    }
}
