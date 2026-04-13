using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Moq;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.dboSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.Models.TaskTrackerSchema;
using UnifiedPlatform.WebApi.Modules.TaskTracker.Services;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.Test.WebApi.Modules.TaskTracker.Services;

[TestClass]
public class ProjectTemplateServiceHistoryTests
{
    [TestMethod]
    public async Task CreateProjectFromTemplateAsync_WhenTemplateSeedsTaskMetadata_RecordsTaskHistory()
    {
        var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new UnifiedPlatformDataContext(options);
        var currentUserService = new Mock<ICurrentUserService>();
        var userService = new Mock<IUserService>();
        var entraUserService = new Mock<IEntraUserService>();
        var projectService = new Mock<IProjectService>();
        var customFieldService = new Mock<ICustomFieldService>();
        var tagService = new Mock<ITagService>();
        var taskListColumnService = new Mock<ITaskListColumnService>();
        var statusService = new Mock<IStatusService>();
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var currentUser = new EntraUser
        {
            Id = 1,
            EntraId = "owner-entra-id",
            Email = "owner@atwell.com",
            DisplayName = "Owner User",
            UserPrincipalName = "owner@atwell.com",
            LastSyncedUtc = now,
            CreatedUtc = now,
            CreatedBy = "seed",
            ModifiedUtc = now,
            ModifiedBy = "seed",
            IsDeleted = false
        };
        var seededEmployee = new EntraUser
        {
            Id = 2,
            EntraId = "employee-1",
            Email = "employee@atwell.com",
            DisplayName = "Employee User",
            UserPrincipalName = "employee@atwell.com",
            LastSyncedUtc = now,
            CreatedUtc = now,
            CreatedBy = "seed",
            ModifiedUtc = now,
            ModifiedBy = "seed",
            IsDeleted = false
        };
        context.EntraUsers.Add(currentUser);
        context.EntraUsers.Add(seededEmployee);

        var template = new TaskTrackerProjectTemplate
        {
            Id = 10,
            Name = "Kickoff Template",
            Description = "Template description",
            CustomFieldDefinitionsJson = JsonSerializer.Serialize(new[]
            {
                new
                {
                    OriginalId = 9001,
                    Label = "Region",
                    Description = "Region",
                    FieldType = "Dropdown",
                    IsRequired = false,
                    DisplayOrder = 0,
                    Options = new[] { "West" }
                },
                new
                {
                    OriginalId = 9002,
                    Label = "Target Date",
                    Description = "Target Date",
                    FieldType = "Date",
                    IsRequired = false,
                    DisplayOrder = 1,
                    Options = Array.Empty<string>()
                },
                new
                {
                    OriginalId = 9003,
                    Label = "Account Manager",
                    Description = "Account Manager",
                    FieldType = "Employee",
                    IsRequired = false,
                    DisplayOrder = 2,
                    Options = Array.Empty<string>()
                }
            }),
            TagsJson = JsonSerializer.Serialize(new[]
            {
                new
                {
                    Name = "Urgent",
                    Color = "#ff0000"
                }
            }),
            CreatedUtc = now,
            CreatedBy = "seed",
            ModifiedUtc = now,
            ModifiedBy = "seed",
            IsDeleted = false
        };
        var templateMember = new TaskTrackerProjectTemplateMember
        {
            Id = 11,
            TemplateId = template.Id,
            EntraUserId = currentUser.Id,
            Role = "Admin",
            CreatedUtc = now,
            CreatedBy = "seed",
            ModifiedUtc = now,
            ModifiedBy = "seed",
            IsDeleted = false
        };
        var templateTask = new TaskTrackerProjectTemplateTask
        {
            Id = 12,
            TemplateId = template.Id,
            Title = "Template Task",
            Description = "Task from template",
            Priority = "High",
            Status = "To Do",
            TagsJson = JsonSerializer.Serialize(new[] { "Urgent" }),
            CustomFieldValuesJson = JsonSerializer.Serialize(new TaskCustomFieldValueViewModel[]
            {
                new()
                {
                    CustomFieldDefinitionId = 9001,
                    OptionValue = "West"
                },
                new()
                {
                    CustomFieldDefinitionId = 9002,
                    DateValue = "2026-04-30T09:00:00Z"
                },
                new()
                {
                    CustomFieldDefinitionId = 9003,
                    EmployeeValue = new UserInfoViewModel
                    {
                        Id = "employee-1",
                        Email = "employee@atwell.com",
                        DisplayName = "Employee User"
                    }
                }
            }),
            CreatedUtc = now,
            CreatedBy = "seed",
            ModifiedUtc = now,
            ModifiedBy = "seed",
            IsDeleted = false
        };
        context.TaskTrackerProjectTemplates.Add(template);
        context.TaskTrackerProjectTemplateMembers.Add(templateMember);
        context.TaskTrackerProjectTemplateTasks.Add(templateTask);
        await context.SaveChangesAsync();

        currentUserService.Setup(x => x.GetCurrentUser()).Returns("DOMAIN\\owner");
        currentUserService.Setup(x => x.GetCurrentUserId()).Returns("owner-entra-id");
        userService.Setup(x => x.GetUserIdAsync("DOMAIN\\owner")).ReturnsAsync("owner-entra-id");
        userService.Setup(x => x.GetUserDetailsAsync("DOMAIN\\owner"))
            .ReturnsAsync(new UserDetails("owner@atwell.com", "Owner User"));
        entraUserService
            .Setup(x => x.GetOrCreateUserAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string entraId, string email, string displayName, CancellationToken _) =>
                context.EntraUsers.First(user => user.EntraId == entraId || user.Email == email));

        projectService
            .Setup(x => x.CreateProjectAsync(It.IsAny<ProjectViewModel>()))
            .ReturnsAsync(new ProjectViewModel { Id = 77, Name = "New Project", Description = "Template description" });
        projectService
            .Setup(x => x.GetProjectByIdAsync(77))
            .ReturnsAsync(new ProjectViewModel { Id = 77, Name = "New Project", Description = "Template description" });
        customFieldService
            .Setup(x => x.CreateCustomFieldAsync(It.IsAny<CreateCustomFieldDefinitionRequest>()))
            .ReturnsAsync((CreateCustomFieldDefinitionRequest request) =>
            {
                if (request.FieldType == "Date")
                {
                    return new CustomFieldDefinitionViewModel
                    {
                        Id = 502,
                        Label = "Target Date",
                        FieldType = "Date",
                        Options = []
                    };
                }

                return new CustomFieldDefinitionViewModel
                {
                    Id = request.FieldType == "Employee" ? 503 : 501,
                    Label = request.FieldType == "Employee" ? "Account Manager" : "Region",
                    FieldType = request.FieldType,
                    Options = request.FieldType == "Dropdown"
                        ?
                        [
                            new CustomFieldOptionViewModel
                            {
                                Id = 601,
                                CustomFieldDefinitionId = 501,
                                Value = "West"
                            }
                        ]
                        : []
                };
            });
        customFieldService
            .Setup(x => x.GetProjectCustomFieldsAsync(77))
            .ReturnsAsync(
            [
                new CustomFieldDefinitionViewModel
                {
                    Id = 501,
                    Label = "Region",
                    FieldType = "Dropdown",
                    Options =
                    [
                        new CustomFieldOptionViewModel
                        {
                            Id = 601,
                            CustomFieldDefinitionId = 501,
                            Value = "West"
                        }
                    ]
                },
                new CustomFieldDefinitionViewModel
                {
                    Id = 502,
                    Label = "Target Date",
                    FieldType = "Date",
                    Options = []
                },
                new CustomFieldDefinitionViewModel
                {
                    Id = 503,
                    Label = "Account Manager",
                    FieldType = "Employee",
                    Options = []
                }
            ]);
        tagService.Setup(x => x.CreateTagAsync(It.IsAny<TagViewModel>()))
            .ReturnsAsync(new TagViewModel { Id = 301, Name = "Urgent", Color = "#ff0000", CreatedUtc = now, CreatedBy = "seed" });
        tagService.Setup(x => x.GetProjectTagsAsync(77))
            .ReturnsAsync(
            [
                new TagViewModel
                {
                    Id = 301,
                    Name = "Urgent",
                    Color = "#ff0000",
                    CreatedUtc = now,
                    CreatedBy = "seed"
                }
            ]);
        taskListColumnService.Setup(x => x.SaveColumnsAsync(It.IsAny<int>(), It.IsAny<List<TaskListColumnViewModel>>()))
            .ReturnsAsync(Result<List<TaskListColumnViewModel>>.Success([]));

        var service = new ProjectTemplateService(
            context,
            currentUserService.Object,
            userService.Object,
            entraUserService.Object,
            projectService.Object,
            customFieldService.Object,
            tagService.Object,
            taskListColumnService.Object,
            statusService.Object);

        await service.CreateProjectFromTemplateAsync(template.Id, "New Project", null);

        var createdTask = await context.TaskTrackerTasks.SingleAsync();
        var taskFieldValues = await context.TaskTrackerTaskCustomFieldValues
            .OrderBy(item => item.Id)
            .ToListAsync();
        var history = await context.TaskTrackerTaskHistories
            .Where(item => item.TaskId == createdTask.Id)
            .OrderBy(item => item.Id)
            .ToListAsync();

        Assert.AreEqual(3, taskFieldValues.Count);
        Assert.AreEqual(new DateOnly(2026, 4, 30), taskFieldValues.Single(item => item.CustomFieldDefinitionId == 502).DateValue);
        Assert.AreEqual(seededEmployee.Id, taskFieldValues.Single(item => item.CustomFieldDefinitionId == 503).EntraUserId);
        Assert.AreEqual(5, history.Count);
        Assert.AreEqual(TaskTrackerHistory.ChangeTypes.Created, history[0].ChangeType);
        Assert.AreEqual(TaskTrackerHistory.CreateSourceValue(TaskTrackerHistory.Sources.TemplateApply, template.Name), history[0].NewValue);
        Assert.AreEqual(TaskTrackerHistory.ChangeTypes.AddTag, history[1].ChangeType);
        Assert.AreEqual("Urgent", history[1].NewValue);
        Assert.AreEqual(TaskTrackerHistory.ChangeTypes.SetCustomField, history[2].ChangeType);
        Assert.AreEqual("Region", history[2].Field);
        Assert.AreEqual("West", history[2].NewValue);
        Assert.AreEqual(TaskTrackerHistory.ChangeTypes.SetCustomField, history[3].ChangeType);
        Assert.AreEqual("Target Date", history[3].Field);
        Assert.AreEqual("2026-04-30", history[3].NewValue);
        Assert.AreEqual(TaskTrackerHistory.ChangeTypes.SetCustomField, history[4].ChangeType);
        Assert.AreEqual("Account Manager", history[4].Field);
        Assert.AreEqual("Employee User", history[4].NewValue);
    }
}
