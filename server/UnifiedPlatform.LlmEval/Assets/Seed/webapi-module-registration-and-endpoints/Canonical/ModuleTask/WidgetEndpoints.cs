namespace ModuleTask;

public static class WidgetEndpoints
{
    public static void Map(FakeApp app, Module module)
    {
        app.MapGet($"{module.RootPath}/items", builder => builder.GetRequiredService<IWidgetService>().GetWidgetSummary());
    }
}
