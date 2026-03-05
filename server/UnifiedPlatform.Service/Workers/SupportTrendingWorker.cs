using UnifiedPlatform.Models.Services;

namespace UnifiedPlatform.Service.Workers;

public class SupportTrendingWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SupportTrendingWorker> _logger;

    // Run weekly on Monday at 2 AM
    private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(1);
    private const int TargetDayOfWeek = (int)DayOfWeek.Monday;
    private const int TargetHour = 2;

    public SupportTrendingWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<SupportTrendingWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Support Trending Worker starting");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (ShouldRunNow())
                {
                    await ProcessTrendingIssuesAsync(stoppingToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing trending issues");
            }

            await Task.Delay(CheckInterval, stoppingToken);
        }

        _logger.LogInformation("Support Trending Worker stopping");
    }

    private static bool ShouldRunNow()
    {
        var now = DateTime.UtcNow;
        return now.DayOfWeek == (DayOfWeek)TargetDayOfWeek
               && now.Hour == TargetHour
               && now.Minute < 5; // Run within first 5 minutes of the hour
    }

    private async Task ProcessTrendingIssuesAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var analysisService = scope.ServiceProvider.GetRequiredService<ITrendingAnalysisService>();

        var result = await analysisService.AnalyzeTrendingIssuesAsync(ct);

        if (result != null)
        {
            _logger.LogInformation(
                "Scheduled trending analysis completed successfully: {IssuesFound} issues, {SnapshotsCreated} snapshots created",
                result.IssuesFound,
                result.SnapshotsCreated);
        }
        else
        {
            _logger.LogError("Scheduled trending analysis failed");
        }
    }
}

