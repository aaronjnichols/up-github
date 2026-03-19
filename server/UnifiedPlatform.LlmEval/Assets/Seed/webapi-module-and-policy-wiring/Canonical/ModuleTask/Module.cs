namespace ModuleTask;

public sealed class Module : BaseModule
{
    public override string RootPath => "/widgets";
    public override string PolicyName => "WidgetViewer";

    public override void Initialize(FakeBuilder builder, FakePolicyRegistry policyRegistry)
    {
        builder.AddScoped<IWidgetService, WidgetService>();
        policyRegistry.Add(PolicyName);
    }

    public override void Configure(FakeApp app)
    {
        WidgetEndpoints.Map(app, this);
    }
}
