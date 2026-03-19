namespace ModuleTask;

public interface IWidgetService
{
    string GetWidgetSummary();
}

public abstract class BaseModule
{
    public abstract string RootPath { get; }
    public abstract void Initialize(FakeBuilder builder);
    public abstract void Configure(FakeApp app);
}

public sealed class FakeBuilder
{
    private readonly Dictionary<Type, Type> _services = new();

    public void AddScoped<TService, TImplementation>()
        where TImplementation : TService, new()
    {
        _services[typeof(TService)] = typeof(TImplementation);
    }

    public bool HasScoped<TService, TImplementation>()
    {
        return _services.TryGetValue(typeof(TService), out var implementation)
            && implementation == typeof(TImplementation);
    }

    public TService GetRequiredService<TService>()
    {
        if (!_services.TryGetValue(typeof(TService), out var implementation))
        {
            throw new InvalidOperationException($"Service not registered: {typeof(TService).Name}");
        }

        return (TService)Activator.CreateInstance(implementation)!;
    }
}

public sealed class FakeApp
{
    private readonly Dictionary<string, Func<FakeBuilder, string>> _routes = new(StringComparer.Ordinal);

    public void MapGet(string path, Func<FakeBuilder, string> handler)
    {
        _routes[path] = handler;
    }

    public bool HasRoute(string path)
    {
        return _routes.ContainsKey(path);
    }

    public string InvokeGet(string path, FakeBuilder builder)
    {
        if (!_routes.TryGetValue(path, out var handler))
        {
            throw new InvalidOperationException($"Route not registered: {path}");
        }

        return handler(builder);
    }
}
