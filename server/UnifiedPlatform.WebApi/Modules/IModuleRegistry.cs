namespace UnifiedPlatform.WebApi.Modules;

public interface IModuleRegistry
{
    IEnumerable<IModule> GetAllModules();
    IModule? GetByCode(string moduleCode);
}
