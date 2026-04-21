namespace UnifiedPlatform.WebApi.Modules;

public record ModuleRoleType(string Name)
{
    public static readonly ModuleRoleType User = new("User");
    public static readonly ModuleRoleType Admin = new("Admin");
    public static readonly ModuleRoleType ExchangeAdmin = new("ExchangeAdmin");

    public string ToClaimName(string moduleCode)
        => $"{moduleCode.ToUpperInvariant()}_{Name.ToUpperInvariant()}";
}
