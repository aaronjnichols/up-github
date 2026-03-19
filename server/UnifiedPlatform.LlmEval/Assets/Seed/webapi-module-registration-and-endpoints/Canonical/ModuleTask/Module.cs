namespace ModuleTask;

public sealed class Module : BaseModule
{
    public override string RootPath => "/widgets";

    public override void Initialize(FakeBuilder builder)
    {
        builder.AddScoped<IWidgetService, WidgetService>();
    }

    public override void Configure(FakeApp app)
    {
        WidgetEndpoints.Map(app, this);
    }
}
