using Microsoft.Graph;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services
{
    public class UserSearchService : IUserSearchService
    {
        private readonly GraphServiceClient _graphClient;

        public UserSearchService(IGraphServiceClientWrapper graphClientWrapper)
        {
            _graphClient = graphClientWrapper.Client;
        }

        public async Task<IEnumerable<UserSearchResultViewModel>> SearchUsersAsync(string query, int maxResults = 10)
        {
            var users = await _graphClient.Users
                .GetAsync(config =>
                {
                    config.QueryParameters.Search = $"\"displayName:{query}\" OR \"mail:{query}\" OR \"userPrincipalName:{query}\"";
                    config.Headers.Add("ConsistencyLevel", "eventual");
                    config.QueryParameters.Top = maxResults;
                    config.QueryParameters.Select = ["id", "displayName", "mail", "userPrincipalName", "jobTitle", "department", "officeLocation"];
                });

            var results = new List<UserSearchResultViewModel>();

            if (users?.Value != null)
            {
                foreach (var user in users.Value)
                {
                    string? photoUrl = null;

                    // Try to get user photo
                    if (!string.IsNullOrEmpty(user.Id))
                    {
                        try
                        {
                            // Check if photo exists
                            var photo = await _graphClient.Users[user.Id].Photo.GetAsync();
                            if (photo != null)
                            {
                                // Return a relative URL for the photo
                                photoUrl = $"/task-tracker/users/{user.Id}/photo";
                            }
                        }
                        catch
                        {
                            // Photo doesn't exist or can't be accessed, leave as null
                        }
                    }

                    results.Add(new UserSearchResultViewModel
                    {
                        Id = user.Id ?? string.Empty,
                        Email = user.Mail ?? user.UserPrincipalName ?? string.Empty,
                        DisplayName = user.DisplayName ?? string.Empty,
                        JobTitle = user.JobTitle,
                        Department = user.Department,
                        OfficeLocation = user.OfficeLocation,
                        PhotoUrl = photoUrl
                    });
                }
            }

            return results;
        }
    }
}
