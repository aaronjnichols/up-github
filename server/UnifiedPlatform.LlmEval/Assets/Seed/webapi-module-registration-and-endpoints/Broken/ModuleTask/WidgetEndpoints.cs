namespace ModuleTask;

public static class WidgetEndpoints
{
    public static void Map(FakeApp app, Module module)
    {
        app.MapGet($"{module.RootPath}/item", _ => "missing-service");
    }
}
