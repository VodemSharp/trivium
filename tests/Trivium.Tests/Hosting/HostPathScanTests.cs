using System.Reflection;
using System.Runtime.CompilerServices;
using Trivium.Hosting;
using Trivium.Tests.Infrastructure;

namespace Trivium.Tests.Hosting;

public sealed class HostPathScanTests
{
    private static readonly Assembly[] _hostPathAssemblies =
    [
        typeof(TriviumContext).Assembly,
        typeof(TriviumServiceCollectionExtensions).Assembly
    ];

    [Fact]
    public void HostPath_DeclaresNoAsyncVoidMethods()
    {
        // Act
        var offenders = _hostPathAssemblies
            .SelectMany(static assembly => assembly.GetTypes())
            .SelectMany(static type => type.GetMethods(IlScanner.AllMembers))
            .Where(IsAsyncVoid)
            .Select(IlScanner.Describe)
            .ToArray();

        // Assert
        Assert.Empty(offenders);
    }

    [Fact]
    public void HostPath_DoesNotCreateUnobservedTasks()
    {
        // Act
        var offenders = _hostPathAssemblies
            .SelectMany(static assembly => IlScanner.ScanAssembly(assembly, IsFireAndForgetTask))
            .ToArray();

        // Assert
        Assert.Empty(offenders);
    }

    [Fact]
    public void HostPath_DoesNotBlockOnAsyncWork()
    {
        // await compiles to GetResult on the awaiter, so compiler-generated state machines are skipped. Blocking
        // members inside async methods are still rejected by the banned-API analyzer at compile time.
        // Act
        var offenders = _hostPathAssemblies
            .SelectMany(static assembly => IlScanner.ScanAssembly(
                assembly,
                IsBlockingCall,
                IsNotAsyncStateMachine))
            .ToArray();

        // Assert
        Assert.Empty(offenders);
    }

    [Fact]
    public void Scan_WhenTheProbeCreatesAFireAndForgetTask_ReportsAnOffender()
    {
        // Arrange
        var probe = typeof(HostPathProbes).GetMethod(nameof(HostPathProbes.RunsTask));
        Assert.NotNull(probe);

        var offenders = new List<string>();

        // Act
        IlScanner.Scan(probe, IsFireAndForgetTask, offenders);

        // Assert
        Assert.NotEmpty(offenders);
    }

    [Fact]
    public void Scan_WhenTheProbeBlocksOnAsyncWork_ReportsAnOffender()
    {
        // Arrange
        var probe = typeof(HostPathProbes).GetMethod(nameof(HostPathProbes.WaitsForTask));
        Assert.NotNull(probe);

        var offenders = new List<string>();

        // Act
        IlScanner.Scan(probe, IsBlockingCall, offenders);

        // Assert
        Assert.NotEmpty(offenders);
    }

    private static bool IsAsyncVoid(MethodInfo method)
    {
        return method.ReturnType == typeof(void)
            && method.IsDefined(typeof(AsyncStateMachineAttribute), inherit: false);
    }

    private static bool IsNotAsyncStateMachine(MethodBase method)
    {
        var declaring = method.DeclaringType;

        return declaring is null || !typeof(IAsyncStateMachine).IsAssignableFrom(declaring);
    }

    private static bool IsFireAndForgetTask(MethodBase method)
    {
        var declaring = method.DeclaringType;

        if (declaring is null)
        {
            return false;
        }

        if (declaring == typeof(Task))
        {
            return method.Name is nameof(Task.Run) or nameof(Task.ContinueWith);
        }

        if (declaring.IsGenericType && declaring.GetGenericTypeDefinition() == typeof(Task<>))
        {
            return method.Name == nameof(Task.ContinueWith);
        }

        if (declaring == typeof(TaskFactory))
        {
            return method.Name == nameof(TaskFactory.StartNew);
        }

        return declaring == typeof(ThreadPool) && method.Name == nameof(ThreadPool.QueueUserWorkItem);
    }

    private static bool IsBlockingCall(MethodBase method)
    {
        var declaring = method.DeclaringType;

        if (declaring is null)
        {
            return false;
        }

        if (declaring == typeof(TaskAwaiter) || declaring == typeof(ValueTaskAwaiter))
        {
            return method.Name == nameof(TaskAwaiter.GetResult);
        }

        if (declaring == typeof(Task))
        {
            return method.Name is nameof(Task.Wait) or nameof(Task.WaitAll) or nameof(Task.WaitAny);
        }

        if (!declaring.IsGenericType)
        {
            return false;
        }

        var definition = declaring.GetGenericTypeDefinition();

        if (definition == typeof(Task<>) || definition == typeof(ValueTask<>))
        {
            return method.Name == "get_Result";
        }

        if (definition == typeof(TaskAwaiter<>) || definition == typeof(ValueTaskAwaiter<>))
        {
            return method.Name == nameof(TaskAwaiter.GetResult);
        }

        return false;
    }

    private static class HostPathProbes
    {
        public static Task RunsTask()
        {
            return Task.Run(static () => { });
        }

        public static void WaitsForTask(Task task)
        {
            task.Wait();
        }
    }
}
