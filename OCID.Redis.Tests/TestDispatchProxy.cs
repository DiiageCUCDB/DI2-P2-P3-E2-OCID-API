using System.Reflection;

namespace OCID.Redis.Tests;

public class TestDispatchProxy : DispatchProxy
{
    private Func<MethodInfo, object?[], object?>? _handler;

    public static T Create<T>(Func<MethodInfo, object?[], object?> handler)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(handler);

        var proxy = Create<T, TestDispatchProxy>();
        ((TestDispatchProxy)(object)proxy)._handler = handler;
        return proxy;
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        if (targetMethod is null)
        {
            throw new InvalidOperationException("The proxy method was not provided.");
        }

        var handler = _handler ?? throw new InvalidOperationException("The proxy handler was not initialized.");
        return handler(targetMethod, args ?? []);
    }
}