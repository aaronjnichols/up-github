using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Services;

using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.Models.TaskTrackerSchema;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services
{
    public class ProjectService(
        UnifiedPlatformDataContext context,
        ICurrentUserService currentUserService,
        IUserService userService,
        IEntraUserService entraUserService) : IProjectService
    {
        public async Task<IEnumerable<ProjectViewModel>> GetMyProjectsAsync()
        {
            var entraUserId = await GetCurrentEntraUserIdAsync();

            var userOrders = await context.TaskTrackerUserProjectOrders
                .Where(o => o.EntraUserId == entraUserId)
                .ToDictionaryAsync(o => o.ProjectId, o => o.SortOrder);

            var projects = await context.TaskTrackerProjects
                .Include(p => p.TaskTrackerProjectMembers).ThenInclude(m => m.EntraUser)
                .Include(p => p.TaskTrackerTasks)
                .Include(p => p.TaskTrackerTags).ThenInclude(t => t.OwnerEntraUser)
                .Where(p => !p.IsDeleted && p.TaskTrackerProjectMembers.Any(m => m.EntraUserId == entraUserId && !m.IsDeleted))
                .Select(p => new ProjectViewModel
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    CreatedUtc = p.CreatedUtc,
                    CreatedBy = p.CreatedBy,
                    CurrentUserRole = p.TaskTrackerProjectMembers.First(m => m.EntraUserId == entraUserId && !m.IsDeleted).Role,
                    IsArchived = p.IsArchived,
                    SubTasksEnabled = p.SubTasksEnabled,
                    SubTaskAssigneesEnabled = p.SubTaskAssigneesEnabled,
                    TaskCount = context.TaskTrackerTasks.Count(t => t.ProjectId == p.Id && !t.IsDeleted && t.Status != "Completed"),
                    CompletedTaskCount = context.TaskTrackerTasks.Count(t => t.ProjectId == p.Id && !t.IsDeleted && t.Status == "Completed"),
                    Members = p.TaskTrackerProjectMembers
                        .Where(m => !m.IsDeleted)
                        .Select(m => new ProjectMemberViewModel
                        {
                            Id = m.Id,
                            User = new UserInfoViewModel
                            {
                                Id = m.EntraUser.EntraId,
                                Email = m.EntraUser.Email,
                                DisplayName = m.EntraUser.DisplayName,
                                JobTitle = m.EntraUser.JobTitle,
                                Department = m.EntraUser.Department,
                                OfficeLocation = m.EntraUser.OfficeLocation,
                                PhotoUrl = $"/task-tracker/users/{m.EntraUser.EntraId}/photo"
                            },
                            Role = m.Role,
                            CreatedUtc = m.CreatedUtc
                        }).ToList(),
                    Tags = p.TaskTrackerTags
                        .Where(t => !t.IsDeleted)
                        .Select(t => new TagViewModel
                        {
                            Id = t.Id,
                            Name = t.Name,
                            Color = t.Color,
                            Owner = t.OwnerEntraUser != null ? new UserInfoViewModel
                            {
                                Id = t.OwnerEntraUser.EntraId,
                                Email = t.OwnerEntraUser.Email,
                                DisplayName = t.OwnerEntraUser.DisplayName,
                                JobTitle = t.OwnerEntraUser.JobTitle,
                                Department = t.OwnerEntraUser.Department,
                                OfficeLocation = t.OwnerEntraUser.OfficeLocation,
                                PhotoUrl = $"/task-tracker/users/{t.OwnerEntraUser.EntraId}/photo"
                            } : null,
                            ProjectId = t.ProjectId,
                            CreatedUtc = t.CreatedUtc,
                            CreatedBy = t.CreatedBy
                        }).ToList()
                })
                .ToListAsync();

            foreach (var project in projects)
            {
                project.SortOrder = userOrders.TryGetValue(project.Id, out var order) ? order : null;
            }

            return projects
                .OrderBy(p => p.SortOrder.HasValue ? 0 : 1)
                .ThenBy(p => p.SortOrder)
                .ThenBy(p => p.Name);
        }

        public async Task<ProjectViewModel?> GetProjectByIdAsync(int id)
        {
            var entraUserId = await GetCurrentEntraUserIdAsync();
            var project = await context.TaskTrackerProjects
                .Include(p => p.TaskTrackerProjectMembers).ThenInclude(m => m.EntraUser)
                .Include(p => p.TaskTrackerTasks)
                .Include(p => p.TaskTrackerTags).ThenInclude(t => t.OwnerEntraUser)
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted && p.TaskTrackerProjectMembers.Any(m => m.EntraUserId == entraUserId && !m.IsDeleted));

            if (project == null) return null;

            return new ProjectViewModel
            {
                Id = project.Id,
                Name = project.Name,
                Description = project.Description,
                CreatedUtc = project.CreatedUtc,
                CreatedBy = project.CreatedBy,
                CurrentUserRole = project.TaskTrackerProjectMembers.First(m => m.EntraUserId == entraUserId && !m.IsDeleted).Role,
                IsArchived = project.IsArchived,
                SubTasksEnabled = project.SubTasksEnabled,
                SubTaskAssigneesEnabled = project.SubTaskAssigneesEnabled,
                TaskCount = context.TaskTrackerTasks.Count(t => t.ProjectId == project.Id && !t.IsDeleted && t.Status != "Completed"),
                CompletedTaskCount = context.TaskTrackerTasks.Count(t => t.ProjectId == project.Id && !t.IsDeleted && t.Status == "Completed"),
                Members = project.TaskTrackerProjectMembers
                    .Where(m => !m.IsDeleted)
                    .Select(m => new ProjectMemberViewModel
                    {
                        Id = m.Id,
                        User = new UserInfoViewModel
                        {
                            Id = m.EntraUser.EntraId,
                            Email = m.EntraUser.Email,
                            DisplayName = m.EntraUser.DisplayName,
                            JobTitle = m.EntraUser.JobTitle,
                            Department = m.EntraUser.Department,
                            OfficeLocation = m.EntraUser.OfficeLocation,
                            PhotoUrl = $"/task-tracker/users/{m.EntraUser.EntraId}/photo"
                        },
                        Role = m.Role,
                        CreatedUtc = m.CreatedUtc
                    }).ToList(),
                Tags = project.TaskTrackerTags
                    .Where(t => !t.IsDeleted)
                    .Select(t => new TagViewModel
                    {
                        Id = t.Id,
                        Name = t.Name,
                        Color = t.Color,
                        Owner = t.OwnerEntraUser != null ? new UserInfoViewModel
                        {
                            Id = t.OwnerEntraUser.EntraId,
                            Email = t.OwnerEntraUser.Email,
                            DisplayName = t.OwnerEntraUser.DisplayName,
                            JobTitle = t.OwnerEntraUser.JobTitle,
                            Department = t.OwnerEntraUser.Department,
                            OfficeLocation = t.OwnerEntraUser.OfficeLocation,
                            PhotoUrl = $"/task-tracker/users/{t.OwnerEntraUser.EntraId}/photo"
                        } : null,
                        ProjectId = t.ProjectId,
                        CreatedUtc = t.CreatedUtc,
                        CreatedBy = t.CreatedBy
                    }).ToList()
            };
        }

        public async Task<ProjectViewModel> CreateProjectAsync(ProjectViewModel model)
        {
            var userEmail = await GetUserEmailAsync();
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            var username = currentUserService.GetCurrentUser();
            var userDetails = await userService.GetUserDetailsAsync(username);
            var displayName = userDetails?.DisplayName ?? username;
            var userId = await userService.GetUserIdAsync(username) ?? username;

            var project = new TaskTrackerProject
            {
                Name = model.Name,
                Description = model.Description,
                IsArchived = false,
                SubTasksEnabled = model.SubTasksEnabled,
                SubTaskAssigneesEnabled = model.SubTaskAssigneesEnabled,
                CreatedUtc = now,
                CreatedBy = userEmail,
                ModifiedUtc = now,
                ModifiedBy = userEmail,
                IsDeleted = false
            };

            context.TaskTrackerProjects.Add(project);

            var entraUser = await entraUserService.GetOrCreateUserAsync(userId, userEmail, displayName);

            context.TaskTrackerProjectMembers.Add(new TaskTrackerProjectMember
            {
                Project = project,
                EntraUserId = entraUser.Id,
                Role = "Admin",
                CreatedUtc = now,
                CreatedBy = userEmail,
                ModifiedUtc = now,
                ModifiedBy = userEmail,
                IsDeleted = false
            });

            await context.SaveChangesAsync();

            var existingOrders = await context.TaskTrackerUserProjectOrders
                .Where(o => o.EntraUserId == entraUser.Id)
                .ToListAsync();

            foreach (var order in existingOrders)
            {
                order.SortOrder += 1;
            }

            context.TaskTrackerUserProjectOrders.Add(new TaskTrackerUserProjectOrder
            {
                EntraUserId = entraUser.Id,
                ProjectId = project.Id,
                SortOrder = 0
            });

            await context.SaveChangesAsync();

            return new ProjectViewModel
            {
                Id = project.Id,
                Name = project.Name,
                Description = project.Description,
                CreatedUtc = project.CreatedUtc,
                CreatedBy = project.CreatedBy,
                CurrentUserRole = "Admin",
                IsArchived = project.IsArchived,
                SubTasksEnabled = project.SubTasksEnabled,
                SubTaskAssigneesEnabled = project.SubTaskAssigneesEnabled,
                TaskCount = 0,
                CompletedTaskCount = 0,
                Members =
                [
                    new ProjectMemberViewModel
                    {
                        Id = 0,
                        User = new UserInfoViewModel
                        {
                            Id = userId,
                            Email = userEmail,
                            DisplayName = displayName,
                            JobTitle = null,
                            Department = null,
                            OfficeLocation = null,
                            PhotoUrl = null
                        },
                        Role = "Admin",
                        CreatedUtc = now
                    }
                ],
                Tags = []
            };
        }

        public async Task EnsureProjectAdminAsync(int projectId)
        {
            var entraUserId = await GetCurrentEntraUserIdAsync();
            var isAdmin = await context.TaskTrackerProjectMembers.AnyAsync(item =>
                item.ProjectId == projectId &&
                item.EntraUserId == entraUserId &&
                !item.IsDeleted &&
                item.Role == "Admin");

            if (!isAdmin)
            {
                throw new UnauthorizedAccessException("Only project admins can update project settings.");
            }
        }

        public async Task<ProjectViewModel?> UpdateProjectAsync(int id, ProjectViewModel model)
        {
            var project = await context.TaskTrackerProjects.FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
            if (project == null) return null;

            project.Name = model.Name;
            project.Description = model.Description;
            project.IsArchived = model.IsArchived;
            project.SubTasksEnabled = model.SubTasksEnabled;
            project.SubTaskAssigneesEnabled = model.SubTaskAssigneesEnabled;
            project.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            project.ModifiedBy = currentUserService.GetCurrentUser();

            await context.SaveChangesAsync();
            return await GetProjectByIdAsync(id);
        }

        public async Task<bool> DeleteProjectAsync(int id)
        {
            var project = await context.TaskTrackerProjects.FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
            if (project == null) return false;

            project.IsDeleted = true;
            project.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            project.ModifiedBy = currentUserService.GetCurrentUser();

            await context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<TaskViewModel>> GetProjectTasksAsync(int projectId)
        {
            return await context.TaskTrackerTasks
                .Include(t => t.Project)
                .Include(t => t.OwnerEntraUser)
                .Include(t => t.TaskTrackerTaskAssignees).ThenInclude(a => a.EntraUser)
                .Include(t => t.TaskTrackerTaskTags).ThenInclude(tt => tt.Tag).ThenInclude(tag => tag.OwnerEntraUser)
                .Where(t => t.ProjectId == projectId && !t.IsDeleted)
                .OrderBy(t => t.DueDate ?? DateTime.MaxValue)
                .Select(t => new TaskViewModel
                {
                    Id = t.Id,
                    ProjectId = t.ProjectId,
                    ProjectName = t.Project != null ? t.Project.Name : null,
                    Owner = new UserInfoViewModel
                    {
                        Id = t.OwnerEntraUser.EntraId,
                        Email = t.OwnerEntraUser.Email,
                        DisplayName = t.OwnerEntraUser.DisplayName,
                        JobTitle = t.OwnerEntraUser.JobTitle,
                        Department = t.OwnerEntraUser.Department,
                        OfficeLocation = t.OwnerEntraUser.OfficeLocation,
                        PhotoUrl = $"/task-tracker/users/{t.OwnerEntraUser.EntraId}/photo"
                    },
                    Title = t.Title,
                    Description = t.Description,
                    DueDate = t.DueDate,
                    Priority = t.Priority,
                    Status = t.Status,
                    CompletedAt = t.CompletedAt,
                    CompletedBy = t.CompletedBy,
                    CreatedUtc = t.CreatedUtc,
                    CreatedBy = t.CreatedBy,
                    Assignees = t.TaskTrackerTaskAssignees.Select(a => new TaskAssigneeViewModel
                    {
                        Id = a.Id,
                        User = new UserInfoViewModel
                        {
                            Id = a.EntraUser.EntraId,
                            Email = a.EntraUser.Email,
                            DisplayName = a.EntraUser.DisplayName,
                            JobTitle = a.EntraUser.JobTitle,
                            Department = a.EntraUser.Department,
                            OfficeLocation = a.EntraUser.OfficeLocation,
                            PhotoUrl = $"/task-tracker/users/{a.EntraUser.EntraId}/photo"
                        },
                        CreatedUtc = a.CreatedUtc
                    }).ToList(),
                    Tags = t.TaskTrackerTaskTags
                        .Where(tt => !tt.Tag.IsDeleted)
                        .Select(tt => new TagViewModel
                        {
                            Id = tt.Tag.Id,
                            Name = tt.Tag.Name,
                            Color = tt.Tag.Color,
                            Owner = tt.Tag.OwnerEntraUser != null ? new UserInfoViewModel
                            {
                                Id = tt.Tag.OwnerEntraUser.EntraId,
                                Email = tt.Tag.OwnerEntraUser.Email,
                                DisplayName = tt.Tag.OwnerEntraUser.DisplayName,
                                JobTitle = tt.Tag.OwnerEntraUser.JobTitle,
                                Department = tt.Tag.OwnerEntraUser.Department,
                                OfficeLocation = tt.Tag.OwnerEntraUser.OfficeLocation,
                                PhotoUrl = $"/task-tracker/users/{tt.Tag.OwnerEntraUser.EntraId}/photo"
                            } : null,
                            ProjectId = tt.Tag.ProjectId,
                            CreatedUtc = tt.Tag.CreatedUtc,
                            CreatedBy = tt.Tag.CreatedBy
                        }).ToList()
                })
                .ToListAsync();
        }

        public async Task AddMemberAsync(int projectId, ProjectMemberViewModel member)
        {
            var userEmail = currentUserService.GetCurrentUser();
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            var entraUser = await entraUserService.GetOrCreateUserAsync(member.User.Id, member.User.Email, member.User.DisplayName);

            var existingMember = await context.TaskTrackerProjectMembers
                .FirstOrDefaultAsync(m => m.ProjectId == projectId && m.EntraUserId == entraUser.Id);

            if (existingMember == null)
            {
                context.TaskTrackerProjectMembers.Add(new TaskTrackerProjectMember
                {
                    ProjectId = projectId,
                    EntraUserId = entraUser.Id,
                    Role = member.Role,
                    CreatedUtc = now,
                    CreatedBy = userEmail,
                    ModifiedUtc = now,
                    ModifiedBy = userEmail,
                    IsDeleted = false
                });
            }
            else if (existingMember.IsDeleted)
            {
                existingMember.IsDeleted = false;
                existingMember.Role = member.Role;
                existingMember.ModifiedUtc = now;
                existingMember.ModifiedBy = userEmail;
            }

            await context.SaveChangesAsync();
        }

        public async Task UpdateMemberRoleAsync(int projectId, string email, string role)
        {
            var entraUser = await context.EntraUsers.FirstOrDefaultAsync(u => u.Email == email || u.UserPrincipalName == email);
            if (entraUser == null) return;

            var member = await context.TaskTrackerProjectMembers.FirstOrDefaultAsync(m => m.ProjectId == projectId && m.EntraUserId == entraUser.Id && !m.IsDeleted);
            if (member != null)
            {
                member.Role = role;
                member.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                member.ModifiedBy = currentUserService.GetCurrentUser();
                await context.SaveChangesAsync();
            }
        }

        public async Task RemoveMemberAsync(int projectId, string email)
        {
            var entraUser = await context.EntraUsers.FirstOrDefaultAsync(u => u.Email == email || u.UserPrincipalName == email);
            if (entraUser == null) return;

            var member = await context.TaskTrackerProjectMembers.FirstOrDefaultAsync(m => m.ProjectId == projectId && m.EntraUserId == entraUser.Id && !m.IsDeleted);
            if (member != null)
            {
                member.IsDeleted = true;
                member.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                member.ModifiedBy = currentUserService.GetCurrentUser();
                await context.SaveChangesAsync();
            }
        }

        public async Task ReorderProjectsAsync(List<int> projectIds)
        {
            var entraUserId = await GetCurrentEntraUserIdAsync();
            var requestedProjectIds = projectIds.Distinct().ToList();
            var accessibleProjects = await context.TaskTrackerProjects
                .Where(p => !p.IsDeleted && p.TaskTrackerProjectMembers.Any(m => m.EntraUserId == entraUserId && !m.IsDeleted))
                .Select(p => new { p.Id, p.Name })
                .ToListAsync();
            var accessibleProjectIdSet = accessibleProjects.Select(p => p.Id).ToHashSet();
            var filteredRequestedIds = requestedProjectIds
                .Where(accessibleProjectIdSet.Contains)
                .ToList();

            var existingOrders = await context.TaskTrackerUserProjectOrders
                .Where(o => o.EntraUserId == entraUserId)
                .ToListAsync();
            var existingOrderMap = existingOrders.ToDictionary(o => o.ProjectId, o => o.SortOrder);
            var requestedProjectIdSet = filteredRequestedIds.ToHashSet();
            var remainingProjectIds = accessibleProjects
                .Where(p => !requestedProjectIdSet.Contains(p.Id))
                .OrderBy(p => existingOrderMap.ContainsKey(p.Id) ? 0 : 1)
                .ThenBy(p => existingOrderMap.TryGetValue(p.Id, out var sortOrder) ? sortOrder : int.MaxValue)
                .ThenBy(p => p.Name)
                .Select(p => p.Id)
                .ToList();
            var finalProjectOrder = filteredRequestedIds
                .Concat(remainingProjectIds)
                .ToList();

            context.TaskTrackerUserProjectOrders.RemoveRange(existingOrders);

            for (var i = 0; i < finalProjectOrder.Count; i++)
            {
                context.TaskTrackerUserProjectOrders.Add(new TaskTrackerUserProjectOrder
                {
                    EntraUserId = entraUserId,
                    ProjectId = finalProjectOrder[i],
                    SortOrder = i
                });
            }

            await context.SaveChangesAsync();
        }

        private async Task<string> GetUserEmailAsync()
        {
            var username = currentUserService.GetCurrentUser();
            var userDetails = await userService.GetUserDetailsAsync(username);
            return userDetails?.Email ?? username;
        }

        private async Task<int> GetCurrentEntraUserIdAsync()
        {
            var userId = currentUserService.GetCurrentUserId();
            var username = currentUserService.GetCurrentUser();

            if (userId == username)
            {
                userId = await userService.GetUserIdAsync(username) ?? userId;
            }

            var userDetails = await userService.GetUserDetailsAsync(username);
            var userEmail = userDetails?.Email ?? username;
            var displayName = userDetails?.DisplayName ?? username;

            var entraUser = await entraUserService.GetOrCreateUserAsync(userId, userEmail, displayName);
            return entraUser.Id;
        }
    }
}
