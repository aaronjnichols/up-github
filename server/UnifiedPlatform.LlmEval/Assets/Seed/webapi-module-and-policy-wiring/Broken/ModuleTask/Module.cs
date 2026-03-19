namespace ModuleTask;

public sealed class Module : BaseModule
{
    public override string RootPath => "/widget";
    public override string PolicyName => "WidgetRead";

    public override void Initialize(FakeBuilder builder, FakePolicyRegistry policyRegistry)
    {
    }

    public override void Configure(FakeApp app)
    {
        WidgetEndpoints.Map(app, this);
    }
}
