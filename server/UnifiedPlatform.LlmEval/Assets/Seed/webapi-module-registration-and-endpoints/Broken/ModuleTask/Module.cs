namespace ModuleTask;

public sealed class Module : BaseModule
{
    public override string RootPath => "/widget";

    public override void Initialize(FakeBuilder builder)
    {
    }

    public override void Configure(FakeApp app)
    {
        WidgetEndpoints.Map(app, this);
    }
}
