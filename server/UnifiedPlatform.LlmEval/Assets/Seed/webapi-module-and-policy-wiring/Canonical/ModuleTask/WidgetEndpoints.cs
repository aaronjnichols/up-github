namespace ModuleTask;

public static class WidgetEndpoints
{
    public static void Map(FakeApp app, Module module)
    {
        var group = app.MapGroup(module.RootPath, module.PolicyName);
        group.MapGet("/items", builder =>
        {
            var service = builder.GetRequiredService<IWidgetService>();
            return service.GetWidgetSummary();
        });
    }
}
