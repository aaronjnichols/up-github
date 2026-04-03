using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.Whiteboard.Services;
using UnifiedPlatform.WebApi.Modules.Whiteboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Whiteboard.Endpoints;

public static class WhiteboardEndpoints
{
    public static void AddWhiteboardEndpoints(this WebApplication app, Module module)
    {
        var group = app.MapGroup(module.RootPath);

        group.MapGet("/", GetBoards)
           .WithName("GetBoards")
           .Produces<List<WhiteboardBoardViewModel>>(StatusCodes.Status200OK);

        group.MapGet("/{id}", GetBoard)
           .WithName("GetBoard")
           .Produces<WhiteboardBoardViewModel>(StatusCodes.Status200OK)
           .Produces(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateBoard)
           .WithName("CreateBoard")
           .Produces<WhiteboardBoardViewModel>(StatusCodes.Status201Created);

        group.MapPut("/{id}", UpdateBoard)
           .WithName("UpdateBoard")
           .Produces<WhiteboardBoardViewModel>(StatusCodes.Status200OK)
           .Produces(StatusCodes.Status404NotFound)
           .Produces(StatusCodes.Status409Conflict);

        group.MapDelete("/{id}", DeleteBoard)
           .WithName("DeleteBoard")
           .Produces(StatusCodes.Status204NoContent)
           .Produces(StatusCodes.Status404NotFound);

        group.MapPost("/{id}/members", AddMember)
           .WithName("AddBoardMember")
           .Produces<WhiteboardMemberViewModel>(StatusCodes.Status200OK)
           .Produces(StatusCodes.Status404NotFound)
           .Produces(StatusCodes.Status401Unauthorized);

        group.MapPut("/{id}/members/{email}", UpdateMemberRole)
           .WithName("UpdateBoardMemberRole")
           .Produces(StatusCodes.Status204NoContent)
           .Produces(StatusCodes.Status404NotFound)
           .Produces(StatusCodes.Status401Unauthorized);

        group.MapDelete("/{id}/members/{email}", RemoveMember)
           .WithName("RemoveBoardMember")
           .Produces(StatusCodes.Status204NoContent)
           .Produces(StatusCodes.Status404NotFound)
           .Produces(StatusCodes.Status401Unauthorized);

        group.MapGet("/users/search", SearchUsers)
           .WithName("SearchWhiteboardUsers")
           .Produces<List<UserSearchResultViewModel>>(StatusCodes.Status200OK);
    }

    private static async Task<IResult> GetBoards(
        [FromServices] IWhiteboardService whiteboardService,
        [FromServices] ICurrentUserService currentUserService)
    {
        var user = currentUserService.GetCurrentUser();
        if (string.IsNullOrEmpty(user)) return Results.Unauthorized();

        var boards = await whiteboardService.GetBoardsAsync(user);
        return Results.Ok(boards);
    }

    private static async Task<IResult> GetBoard(
        int id,
        [FromServices] IWhiteboardService whiteboardService,
        [FromServices] ICurrentUserService currentUserService)
    {
        var user = currentUserService.GetCurrentUser();
        if (string.IsNullOrEmpty(user)) return Results.Unauthorized();

        var board = await whiteboardService.GetBoardAsync(id, user);
        return board != null ? Results.Ok(board) : Results.NotFound();
    }

    private static async Task<IResult> CreateBoard(
        [FromBody] WhiteboardBoardViewModel boardVm,
        [FromServices] IWhiteboardService whiteboardService,
        [FromServices] ICurrentUserService currentUserService)
    {
        var user = currentUserService.GetCurrentUser();
        if (string.IsNullOrEmpty(user)) return Results.Unauthorized();

        var createdBoard = await whiteboardService.CreateBoardAsync(boardVm, user);
        return Results.Created($"/whiteboard/{createdBoard.Id}", createdBoard);
    }

    private static async Task<IResult> UpdateBoard(
        int id,
        [FromBody] WhiteboardBoardViewModel boardVm,
        [FromServices] IWhiteboardService whiteboardService,
        [FromServices] ICurrentUserService currentUserService)
    {
        var user = currentUserService.GetCurrentUser();
        if (string.IsNullOrEmpty(user)) return Results.Unauthorized();

        try
        {
            var updatedBoard = await whiteboardService.UpdateBoardAsync(id, boardVm, user);
            return updatedBoard != null ? Results.Ok(updatedBoard) : Results.NotFound();
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException)
        {
            return Results.Conflict("The board was modified by another request. Please refresh and try again.");
        }
    }

    private static async Task<IResult> DeleteBoard(
        int id,
        [FromServices] IWhiteboardService whiteboardService,
        [FromServices] ICurrentUserService currentUserService)
    {
        var user = currentUserService.GetCurrentUser();
        if (string.IsNullOrEmpty(user)) return Results.Unauthorized();

        var deleted = await whiteboardService.DeleteBoardAsync(id, user);
        return deleted ? Results.NoContent() : Results.NotFound();
    }

    private static async Task<IResult> AddMember(
        int id,
        [FromBody] WhiteboardMemberViewModel member,
        [FromServices] IWhiteboardService whiteboardService,
        [FromServices] ICurrentUserService currentUserService)
    {
        var user = currentUserService.GetCurrentUser();
        if (string.IsNullOrEmpty(user)) return Results.Unauthorized();

        try
        {
            var result = await whiteboardService.AddMemberAsync(id, member, user);
            return Results.Ok(result);
        }
        catch (UnauthorizedAccessException)
        {
            return Results.Unauthorized();
        }
        catch (Exception ex)
        {
            return Error.Validation(ex.Message).ToProblemResult();
        }
    }

    private static async Task<IResult> UpdateMemberRole(
        int id,
        string email,
        [FromBody] string role,
        [FromServices] IWhiteboardService whiteboardService,
        [FromServices] ICurrentUserService currentUserService)
    {
        var user = currentUserService.GetCurrentUser();
        if (string.IsNullOrEmpty(user)) return Results.Unauthorized();

        try
        {
            await whiteboardService.UpdateMemberRoleAsync(id, email, role, user);
            return Results.NoContent();
        }
        catch (UnauthorizedAccessException)
        {
            return Results.Unauthorized();
        }
        catch (Exception ex)
        {
            return Error.Validation(ex.Message).ToProblemResult();
        }
    }

    private static async Task<IResult> RemoveMember(
        int id,
        string email,
        [FromServices] IWhiteboardService whiteboardService,
        [FromServices] ICurrentUserService currentUserService)
    {
        var user = currentUserService.GetCurrentUser();
        if (string.IsNullOrEmpty(user)) return Results.Unauthorized();

        try
        {
            await whiteboardService.RemoveMemberAsync(id, email, user);
            return Results.NoContent();
        }
        catch (UnauthorizedAccessException)
        {
            return Results.Unauthorized();
        }
        catch (Exception ex)
        {
            return Error.Validation(ex.Message).ToProblemResult();
        }
    }

    private static async Task<IResult> SearchUsers(
        [FromQuery] string query,
        [FromServices] IUserSearchService userSearchService)
    {
        if (string.IsNullOrWhiteSpace(query)) return Error.Validation("Query is required.").ToProblemResult();
        var results = await userSearchService.SearchUsersAsync(query);
        return Results.Ok(results);
    }
}
