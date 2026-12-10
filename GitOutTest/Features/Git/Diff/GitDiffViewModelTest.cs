using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Threading;
using GitOut.Features.Text;
using NUnit.Framework;

namespace GitOut.Features.Git.Diff;

public class GitDiffViewModelTest
{
    private static DiffDisplayOptions CreateDisplayOptions() =>
        new(1.0, Brushes.Gray, Brushes.White);

    private static GitDiffHunk CreateLargeHunk(int lineCount)
    {
        var lines = new List<string>(lineCount + 1) { $"@@ -1,{lineCount} +1,{lineCount} @@" };
        for (int i = 0; i < lineCount; i++)
        {
            lines.Add($"+public class Sample{i} {{ }}");
        }
        return GitDiffHunk.Parse(lines);
    }

    [Test]
    public async Task ParseDiffAsyncShouldThrowOperationCanceledExceptionWhenCancelled()
    {
        GitDiffHunk hunk = CreateLargeHunk(200);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThatAsync(
            () => GitDiffViewModel.ParseDiffAsync([hunk], CreateDisplayOptions(), cts.Token),
            Throws.InstanceOf<OperationCanceledException>()
        );
    }

    [Test]
    [Apartment(ApartmentState.STA)]
    public void ParseDiffAsyncShouldYieldAndBuildFlowDocumentForMultipleBatches()
    {
        GitDiffHunk hunk = CreateLargeHunk(120);
        Dispatcher dispatcher = Dispatcher.CurrentDispatcher;
        SynchronizationContext.SetSynchronizationContext(
            new DispatcherSynchronizationContext(dispatcher)
        );

        var frame = new DispatcherFrame();
        Task<GitDiffViewModel> task = GitDiffViewModel.ParseDiffAsync(
            [hunk],
            CreateDisplayOptions()
        );
        _ = task.ContinueWith(
            _ => frame.Continue = false,
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default
        );
        Dispatcher.PushFrame(frame);

        GitDiffViewModel result = task.GetAwaiter().GetResult();
        Assert.That(result.Document, Is.Not.Null);
        Assert.That(result.LineNumbers.Count(), Is.EqualTo(121));
        Assert.That(result.DiffContexts.Count, Is.EqualTo(121));
    }
}
