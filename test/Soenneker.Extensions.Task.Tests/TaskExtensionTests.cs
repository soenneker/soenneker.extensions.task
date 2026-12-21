using AwesomeAssertions;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Soenneker.Extensions.Task.Tests;

public class TaskExtensionTests
{
    [Test]
    public void FireAndForgetSafe_ReportsFaultOnceAndIgnoresCancellation()
    {
        var error = new InvalidOperationException();
        var calls = 0;
        Exception? received = null;
        System.Threading.Tasks.Task.FromException<int>(error).FireAndForgetSafe(ex =>
        {
            received = ex;
            calls++;
            throw new InvalidOperationException();
        });
        System.Threading.Tasks.Task.FromCanceled(new CancellationToken(true)).FireAndForgetSafe(_ => calls++);

        calls.Should().Be(1);
        received.Should().BeSameAs(error);
    }

    [Test]
    public void AwaitSyncSafe_Task_CompletesSuccessfully()
    {
        System.Threading.Tasks.Task completedTask = System.Threading.Tasks.Task.Delay(100);
        Action act = () => completedTask.AwaitSyncSafe();
        act.Should().NotThrow();
    }

    [Test]
    public void AwaitSyncSafe_Task_ThrowsException()
    {
        System.Threading.Tasks.Task faultedTask = System.Threading.Tasks.Task.FromException(new InvalidOperationException("Oops!"));
        Action act = () => faultedTask.AwaitSyncSafe();
        act.Should().Throw<InvalidOperationException>().WithMessage("Oops!");
    }

    [Test]
    public void AwaitSyncSafe_Task_IsCancelled()
    {
        using var cts = new CancellationTokenSource();
        System.Threading.Tasks.Task task = System.Threading.Tasks.Task.Run(async () =>
        {
            await System.Threading.Tasks.Task.Delay(5000, cts.Token);
        }, cts.Token);

        cts.Cancel();

        Action act = () => task.AwaitSyncSafe(cts.Token);
        act.Should().Throw<OperationCanceledException>();
    }

    [Test]
    public void AwaitSyncSafe_TaskOfT_CompletesSuccessfully()
    {
        Task<int> task = System.Threading.Tasks.Task.FromResult(42);
        int result = task.AwaitSyncSafe();
        result.Should().Be(42);
    }

    [Test]
    public void AwaitSyncSafe_TaskOfT_ThrowsException()
    {
        Task<int> task = System.Threading.Tasks.Task.FromException<int>(new InvalidOperationException("Broken"));
        Action act = () => task.AwaitSyncSafe();
        act.Should().Throw<InvalidOperationException>().WithMessage("Broken");
    }

    [Test]
    public void AwaitSyncSafe_TaskOfT_IsCancelled()
    {
        using var cts = new CancellationTokenSource();
        Task<int> task = System.Threading.Tasks.Task.Run(async () =>
        {
            await System.Threading.Tasks.Task.Delay(5000, cts.Token);
            return 5;
        }, cts.Token);

        cts.Cancel();

        Action act = () => task.AwaitSyncSafe(cts.Token);
        act.Should().Throw<OperationCanceledException>();
    }

    [Test]
    public void Observing_without_a_handler_preserves_the_original_fault()
    {
        var error = new InvalidOperationException();
        var source = new TaskCompletionSource<int>();
        source.Task.FireAndForgetSafe();
        source.SetException(error);
        source.Task.FireAndForgetSafe();
        source.Task.Exception!.InnerException.Should().BeSameAs(error);
    }
}
