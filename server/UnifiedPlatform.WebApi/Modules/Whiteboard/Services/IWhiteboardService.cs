using UnifiedPlatform.WebApi.Modules.Whiteboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Whiteboard.Services;

public interface IWhiteboardService
{
    Task<List<WhiteboardBoardViewModel>> GetBoardsAsync(string userEmail);
    Task<WhiteboardBoardViewModel?> GetBoardAsync(int id, string userEmail);
    Task<WhiteboardBoardViewModel> CreateBoardAsync(WhiteboardBoardViewModel board, string userEmail);
    Task<WhiteboardBoardViewModel?> UpdateBoardAsync(int id, WhiteboardBoardViewModel board, string userEmail);
    Task<bool> DeleteBoardAsync(int id, string userEmail);
    Task AddElementAsync(int boardId, WhiteboardElementViewModel element, string userEmail);
    Task UpdateElementAsync(int boardId, WhiteboardElementViewModel element, string userEmail);
    Task UpdateElementsAsync(int boardId, List<WhiteboardElementViewModel> elements, string userEmail);
    Task DeleteElementAsync(int boardId, string elementId, string userEmail);
    Task UpdateViewportAsync(int boardId, string viewportJson, string userEmail);
    Task UpdateBoardNameAsync(int boardId, string name, string userEmail);

    // Member Management
    Task<WhiteboardMemberViewModel> AddMemberAsync(int boardId, WhiteboardMemberViewModel member, string currentUserEmail);
    Task RemoveMemberAsync(int boardId, string email, string currentUserEmail);
    Task UpdateMemberRoleAsync(int boardId, string email, string role, string currentUserEmail);
}
