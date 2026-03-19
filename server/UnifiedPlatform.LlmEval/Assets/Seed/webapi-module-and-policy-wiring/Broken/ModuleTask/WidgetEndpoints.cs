namespace ModuleTask;

public static class WidgetEndpoints
{
    public static void Map(FakeApp app, Module module)
    {
        var group = app.MapGroup(module.RootPath, module.PolicyName);
        group.MapGet("/item", _ => "missing-service");
    }
}
