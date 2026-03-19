namespace ModuleTask;

public interface IWidgetService
{
    string GetWidgetSummary();
}

public abstract class BaseModule
{
    public abstract string RootPath { get; }
    public abstract string PolicyName { get; }
    public abstract void Initialize(FakeBuilder builder, FakePolicyRegistry policyRegistry);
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

public sealed class FakePolicyRegistry
{
    private readonly HashSet<string> _policies = new(StringComparer.Ordinal);

    public void Add(string policyName)
    {
        _policies.Add(policyName);
    }

    public bool Has(string policyName)
    {
        return _policies.Contains(policyName);
    }
}

public sealed class FakeApp
{
    private readonly Dictionary<string, (string Policy, Func<FakeBuilder, string> Handler)> _routes = new(StringComparer.Ordinal);

    public FakeRouteGroup MapGroup(string rootPath, string policyName)
    {
        return new FakeRouteGroup(rootPath, policyName, this);
    }

    public bool HasRoute(string path, string policyName)
    {
        return _routes.TryGetValue(path, out var route)
            && string.Equals(route.Policy, policyName, StringComparison.Ordinal);
    }

    public string InvokeGet(string path, FakeBuilder builder)
    {
        if (!_routes.TryGetValue(path, out var route))
        {
            throw new InvalidOperationException($"Route not registered: {path}");
        }

        return route.Handler(builder);
    }

    internal void MapGet(string path, string policyName, Func<FakeBuilder, string> handler)
    {
        _routes[path] = (policyName, handler);
    }
}

public sealed class FakeRouteGroup(string rootPath, string policyName, FakeApp app)
{
    public void MapGet(string relativePath, Func<FakeBuilder, string> handler)
    {
        app.MapGet($"{rootPath}{relativePath}", policyName, handler);
    }
}
