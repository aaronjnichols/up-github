using Microsoft.AspNetCore.SignalR;

namespace UnifiedPlatform.WebApi.Hubs;

public interface IMainHubContext
{
    IHubClients Clients { get; }
    IGroupManager Groups { get; }
}

public class MainHubContext : IMainHubContext
{
    private readonly IHubContext<MainHub> _hubContext;

    public MainHubContext(IHubContext<MainHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public IHubClients Clients => _hubContext.Clients;
    public IGroupManager Groups => _hubContext.Groups;
}
