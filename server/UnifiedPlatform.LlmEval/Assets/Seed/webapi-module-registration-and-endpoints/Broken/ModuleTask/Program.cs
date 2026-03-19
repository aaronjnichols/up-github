using ModuleTask;

var module = new Module();
var builder = new FakeBuilder();
var app = new FakeApp();

module.Initialize(builder);
module.Configure(app);

AssertTrue(builder.HasScoped<IWidgetService, WidgetService>(), "service registration");
AssertTrue(app.HasRoute("/widgets/items"), "route registration");
AssertEqual("alpha,beta", app.InvokeGet("/widgets/items", builder), "route response");

Console.WriteLine("webapi-module-registration-and-endpoints validator passed");

static void AssertTrue(bool condition, string name)
{
    if (!condition)
    {
        throw new InvalidOperationException($"{name}: expected true.");
    }
}

static void AssertEqual(string expected, string actual, string name)
{
    if (!string.Equals(expected, actual, StringComparison.Ordinal))
    {
        throw new InvalidOperationException($"{name}: expected '{expected}' but found '{actual}'.");
    }
}
