using Dapper;
using Microsoft.Data.SqlClient;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.Observatory.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Observatory.Services;

public class ObservatoryActivityRepository : IObservatoryActivityRepository
{
    private const string FinalizeTimedOutSessionsSql = """
        UPDATE [Observatory].[ObservatoryActivity]
        SET
            [Ended] = [LastSeen] + @SessionTimeoutMs,
            [EndReason] = 'Timeout'
        WHERE [Ended] IS NULL
            AND ([LastSeen] + @SessionTimeoutMs) <= @Now;
        """;

    private const string EndSessionsForOtherModulesSql = """
        UPDATE [Observatory].[ObservatoryActivity]
        SET
            [Ended] = [LastSeen],
            [EndReason] = 'NavigatedAway'
        WHERE [Username] = @Username
            AND [ModuleCode] <> @ModuleCode
            AND [Ended] IS NULL;
        """;

    private const string UpdateActiveSessionSql = """
        ;WITH SessionToUpdate AS (
            SELECT TOP (1) *
            FROM [Observatory].[ObservatoryActivity]
            WHERE [Username] = @Username
                AND [ModuleCode] = @ModuleCode
                AND [Ended] IS NULL
            ORDER BY [LastSeen] DESC
        )
        UPDATE SessionToUpdate
        SET
            [Route] = @Route,
            [LastSeen] = @Now,
            [InteractionCount] = [InteractionCount] + @InteractionIncrement;
        """;

    private const string InsertSessionSql = """
        INSERT INTO [Observatory].[ObservatoryActivity]
        (
            [Username],
            [ModuleCode],
            [Route],
            [Started],
            [LastSeen],
            [Ended],
            [EndReason],
            [InteractionCount]
        )
        VALUES
        (
            @Username,
            @ModuleCode,
            @Route,
            @Started,
            @LastSeen,
            @Ended,
            @EndReason,
            @InteractionCount
        );
        """;

    private const string GetLogsSql = """
        SELECT TOP (@Limit)
            CONVERT(VARCHAR(36), [Id]) AS [Id],
            [Username],
            [ModuleCode],
            [Route],
            [Started],
            [LastSeen],
            [Ended],
            [EndReason],
            [InteractionCount]
        FROM [Observatory].[ObservatoryActivity]
        WHERE (
                @HistoricalOnly = CAST(0 AS bit)
                AND [Ended] IS NULL
            )
            OR (
                @HistoricalOnly = CAST(1 AS bit)
                AND [Ended] IS NOT NULL
            )
        ORDER BY [LastSeen] DESC;
        """;

    private readonly string _connectionString;

    public ObservatoryActivityRepository(IConfigurationService configurationService)
    {
        _connectionString = configurationService.UnifiedPlatformConnectionString;
    }

    public async Task FinalizeTimedOutSessionsAsync(long now, long sessionTimeoutMs)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.ExecuteAsync(
            FinalizeTimedOutSessionsSql,
            new
            {
                Now = now,
                SessionTimeoutMs = sessionTimeoutMs,
            });
    }

    public async Task EndSessionsForOtherModulesAsync(string username, string moduleCode)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.ExecuteAsync(
            EndSessionsForOtherModulesSql,
            new
            {
                Username = username,
                ModuleCode = moduleCode,
            });
    }

    public async Task<int> TryUpdateActiveSessionAsync(
        string username,
        string moduleCode,
        string route,
        int interactionIncrement,
        long now)
    {
        await using var connection = new SqlConnection(_connectionString);
        return await connection.ExecuteAsync(
            UpdateActiveSessionSql,
            new
            {
                Username = username,
                ModuleCode = moduleCode,
                Route = route,
                InteractionIncrement = interactionIncrement,
                Now = now,
            });
    }

    public async Task InsertSessionAsync(ObservatoryActivityLogViewModel session)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.ExecuteAsync(
            InsertSessionSql,
            new
            {
                session.Username,
                session.ModuleCode,
                session.Route,
                session.Started,
                session.LastSeen,
                session.Ended,
                session.EndReason,
                session.InteractionCount,
            });
    }

    public async Task<IReadOnlyList<ObservatoryActivityLogViewModel>> GetLogsAsync(bool historicalOnly, int limit)
    {
        await using var connection = new SqlConnection(_connectionString);
        var rows = await connection.QueryAsync<ObservatoryActivityLogViewModel>(
            GetLogsSql,
            new
            {
                HistoricalOnly = historicalOnly,
                Limit = limit,
            });
        return rows.AsList();
    }
}
