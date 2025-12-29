namespace UnifiedPlatform.WebApi.Modules;

public class ModuleRegistry(IEnumerable<IModule> modules) : IModuleRegistry
{
    private readonly Dictionary<string, IModule> _modules = modules
        .ToDictionary(m => m.ModuleCode, StringComparer.OrdinalIgnoreCase);

    public IEnumerable<IModule> GetAllModules() => _modules.Values;

    public IModule? GetByCode(string moduleCode)
        => _modules.GetValueOrDefault(moduleCode);
}
