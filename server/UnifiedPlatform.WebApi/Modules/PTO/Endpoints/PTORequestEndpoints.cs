using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.PTOSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.PTO.Services;
using UnifiedPlatform.WebApi.Modules.PTO.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.PTO
{
    public static class PTORequestEndpoints
    {
        private static string containerName = "portal-pto";

        public static void AddPTORequestEndpoints(this WebApplication app, IModule module)
        {
            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/requests/{id}"), GetPTORequestById)
               .WithName("GetPTORequestById")
               .Produces<PTORequestViewModel>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/requests/attachments/{id}"), GetAttachmentsById)
               .WithName("GetAttachmentsById")
               .Produces<IEnumerable<FileAttachmentViewModel>>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/requests"), GetAllScheduledRequests)
               .WithName("GetAllScheduledRequests")
               .Produces<IEnumerable<PTORequestViewModel>>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/requests/approved/{id}"), GetApprovedUpcomingEmployeeRequests)
               .WithName("GetApprovedUpcomingEmployeeRequests")
               .Produces<IEnumerable<PTORequestViewModel>>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/requests/pending/{id}"), GetPendingUpcomingEmployeeRequests)
               .WithName("GetPendingUpcomingEmployeeRequests")
               .Produces<IEnumerable<PTORequestViewModel>>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapPost(UrlExtensions.CombineUrlPath(module.RootPath, "/requests/approved"), GetApprovedUpcomingEmployeesRequests)
               .WithName("GetApprovedUpcomingEmployeesRequests")
               .Produces<IEnumerable<PTORequestViewModel>>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapPost(UrlExtensions.CombineUrlPath(module.RootPath, "/requests/pending"), GetPendingUpcomingEmployeesRequests)
               .WithName("GetPendingUpcomingEmployeesRequests")
               .Produces<IEnumerable<PTORequestViewModel>>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/requests/ytd/{id}"), GetPTOUsedYTD)
               .WithName("GetPTOUsedYTD")
               .Produces<IEnumerable<PTOHistory>>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapPost(UrlExtensions.CombineUrlPath(module.RootPath, "/requests/ytd"), GetPTOUsedYTDs)
               .WithName("GetPTOUsedYTDs")
               .Produces<IEnumerable<PTOHistory>>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapPost(UrlExtensions.CombineUrlPath(module.RootPath, "/requests"), AddPTORequest)
               .WithName("AddPTORequest")
               .Produces<PTORequestViewModel>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapPut(UrlExtensions.CombineUrlPath(module.RootPath, "/requests/{id}"), UpdatePTORequest)
               .WithName("UpdatePTORequest")
               .Produces<PTORequestViewModel>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapPost(UrlExtensions.CombineUrlPath(module.RootPath, "/requests/{id}/approve"), ApprovePTORequest)
               .WithName("ApprovePTORequest")
               .Produces<PTORequestViewModel>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapPost(UrlExtensions.CombineUrlPath(module.RootPath, "/requests/{id}/deny"), DenyPTORequest)
               .WithName("DenyPTORequest")
               .Produces<PTORequestViewModel>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/holidays"), GetHolidays)
               .WithName("GetHolidays")
               .Produces<IEnumerable<PtoHoliday>>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapPost(UrlExtensions.CombineUrlPath(module.RootPath, "/requests/AddAttendee"), AddAttendeeToEvent)
               .WithName("AddAttendeeToEvent")
               .Produces<PTORequestViewModel>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);
        }

        public static async Task<IResult> GetPTORequestById(IRequestsService requestsService, ICurrentUserService currentUserService, int id)
        {
            var username = currentUserService.GetCurrentUser();

            var requestResult = await requestsService.GetRequestByIdAsync(id);
            if (requestResult.IsFailure)
                return Results.NotFound(requestResult.Error.Description);

            var authResult = await requestsService.CanUserAccessRequestAsync(requestResult.Value, username);
            if (authResult.IsFailure || !authResult.Value)
                return Results.Unauthorized();

            return Results.Ok(requestResult.Value);
        }

        public static async Task<IResult> GetAttachmentsById(IRequestsService requestsService, ICurrentUserService currentUserService, [FromRoute] int id)
        {
            var username = currentUserService.GetCurrentUser();

            var requestResult = await requestsService.GetRequestByIdAsync(id);
            if (requestResult.IsFailure)
                return Results.NotFound(requestResult.Error.Description);

            var authResult = await requestsService.CanUserAccessRequestAsync(requestResult.Value, username);
            if (authResult.IsFailure || !authResult.Value)
                return Results.Unauthorized();

            var attachmentsResult = await requestsService.GetAttachmentsByRequestIdAsync(id);
            return attachmentsResult.Match(
                onSuccess: attachments => Results.Ok(attachments),
                onFailure: error => Results.Problem(error.Description));
        }

        public static async Task<IResult> GetAllScheduledRequests(
            IRequestsService requestsService,
            IClaimsService claimsService,
            ICurrentUserService currentUserService,
            IEmployeesService employeesService)
        {
            var username = currentUserService.GetCurrentUser();

            var userResult = await employeesService.GetEmployeeByIdOrUsernameAsync(username);
            if (userResult.IsFailure)
                return Results.Unauthorized();

            bool isAdmin = await claimsService.HasClaimAsync(username, "PTO_ADMIN");
            if (!isAdmin) { return Results.Unauthorized(); }

            var requestsResult = await requestsService.GetAllScheduledRequestsAsync();
            return requestsResult.Match(
                onSuccess: requests => Results.Ok(requests),
                onFailure: error => Results.Problem(error.Description));
        }

        public static async Task<IResult> GetApprovedUpcomingEmployeesRequests(IRequestsService requestsService, ICurrentUserService currentUserService, [FromBody] string[] ids)
        {
            var username = currentUserService.GetCurrentUser();

            var requestsResult = await requestsService.GetApprovedUpcomingEmployeesRequestsAsync(ids);
            if (requestsResult.IsFailure)
                return Results.BadRequest(requestsResult.Error.Description);

            var requests = requestsResult.Value;
            if (requests.Any())
            {
                var authResult = await requestsService.CanUserAccessRequestAsync(requests.First(), username);
                if (authResult.IsFailure || !authResult.Value)
                    return Results.Unauthorized();
            }

            return Results.Ok(requests);
        }

        public static async Task<IResult> GetPendingUpcomingEmployeesRequests(IRequestsService requestsService, ICurrentUserService currentUserService, [FromBody] string[] ids)
        {
            var username = currentUserService.GetCurrentUser();

            var requestsResult = await requestsService.GetPendingUpcomingEmployeesRequestsAsync(ids);
            if (requestsResult.IsFailure)
                return Results.BadRequest(requestsResult.Error.Description);

            var requests = requestsResult.Value;
            if (requests.Any())
            {
                var authResult = await requestsService.CanUserAccessRequestAsync(requests.First(), username);
                if (authResult.IsFailure || !authResult.Value)
                    return Results.Unauthorized();
            }

            return Results.Ok(requests);
        }

        public static async Task<IResult> GetApprovedUpcomingEmployeeRequests(IRequestsService requestsService, ICurrentUserService currentUserService, string id)
        {
            var username = currentUserService.GetCurrentUser();

            var requestsResult = await requestsService.GetApprovedUpcomingEmployeeRequestsAsync(id);
            if (requestsResult.IsFailure)
                return Results.BadRequest(requestsResult.Error.Description);

            var requests = requestsResult.Value;
            if (requests.Any())
            {
                var authResult = await requestsService.CanUserAccessRequestAsync(requests.First(), username);
                if (authResult.IsFailure || !authResult.Value)
                    return Results.Unauthorized();
            }

            return Results.Ok(requests);
        }

        public static async Task<IResult> GetPendingUpcomingEmployeeRequests(IRequestsService requestsService, ICurrentUserService currentUserService, string id)
        {
            var username = currentUserService.GetCurrentUser();

            var requestsResult = await requestsService.GetPendingUpcomingEmployeeRequestsAsync(id);
            if (requestsResult.IsFailure)
                return Results.BadRequest(requestsResult.Error.Description);

            var requests = requestsResult.Value;
            if (requests.Any())
            {
                var authResult = await requestsService.CanUserAccessRequestAsync(requests.First(), username);
                if (authResult.IsFailure || !authResult.Value)
                    return Results.Unauthorized();
            }

            return Results.Ok(requests);
        }

        public static async Task<IResult> GetPTOUsedYTD(IRequestsService requestsService, ICurrentUserService currentUserService, string id)
        {
            var username = currentUserService.GetCurrentUser();

            var historiesResult = await requestsService.GetPTOUsedYTDAsync(id);
            if (historiesResult.IsFailure)
                return Results.BadRequest(historiesResult.Error.Description);

            var histories = historiesResult.Value;
            if (histories.Any())
            {
                var authResult = await requestsService.CanUserAccessRequestAsync(histories.First(), username);
                if (authResult.IsFailure || !authResult.Value)
                    return Results.Unauthorized();
            }

            return Results.Ok(histories);
        }

        public static async Task<IResult> GetPTOUsedYTDs(IRequestsService requestsService, ICurrentUserService currentUserService, [FromBody] string[] ids)
        {
            var username = currentUserService.GetCurrentUser();

            var historiesResult = await requestsService.GetPTOUsedYTDsAsync(ids);
            if (historiesResult.IsFailure)
                return Results.BadRequest(historiesResult.Error.Description);

            var histories = historiesResult.Value;
            if (histories.Any())
            {
                var authResult = await requestsService.CanUserAccessRequestAsync(histories.First(), username);
                if (authResult.IsFailure || !authResult.Value)
                    return Results.Unauthorized();
            }

            return Results.Ok(histories);
        }

        public static async Task<IResult> AddPTORequest(IFileService fileService,
                                                        ICalendarService calendarService,
                                                        IEmployeesService employeesService,
                                                        IRequestsService requestsService,
                                                        ICurrentUserService currentUserService,
                                                        EmailService emailService,
                                                        HttpRequest request)
        {
            var username = currentUserService.GetCurrentUser();
            var form = await request.ReadFormAsync();
            var formdata = form["request"].FirstOrDefault();
            if (string.IsNullOrEmpty(formdata))
                return Results.BadRequest("Request data not provided.");

            var ptoRequest = JsonSerializer.Deserialize<PtoRequest>(formdata, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            ptoRequest!.StartDate = requestsService.RoundToNearestHalfHour(ptoRequest.StartDate);
            ptoRequest.EndDate = requestsService.RoundToNearestHalfHour(ptoRequest.EndDate);

            var holidaysResult = await requestsService.GetHolidaysAsDateTimeAsync();
            if (holidaysResult.IsFailure)
                return Results.Problem(holidaysResult.Error.Description);

            var workHoursResult = requestsService.CalculateWorkHours(ptoRequest.StartDate, ptoRequest.EndDate, holidaysResult.Value);
            if (workHoursResult.IsFailure)
                return Results.BadRequest(workHoursResult.Error.Description);

            ptoRequest.TotalHours = workHoursResult.Value;

            var addResult = await requestsService.AddRequestAsync(ptoRequest);
            if (addResult.IsFailure)
            {
                Console.WriteLine($"Failed to create new PTO Request: {addResult.Error.Description}");
                return Results.Problem(addResult.Error.Description);
            }

            var userResult = await employeesService.GetEmployeeByIdOrUsernameAsync(username);
            if (userResult.IsFailure)
                return Results.NotFound(userResult.Error.Description);

            var user = userResult.Value;
            var supervisorResult = await employeesService.GetEmployeeByIdOrUsernameAsync(user.SupervisorNumber);
            if (supervisorResult.IsFailure)
                return Results.NotFound(supervisorResult.Error.Description);

            var supervisor = supervisorResult.Value;
            List<string> attendees = [user.Email, supervisor.Email];

            CalendarEvent newCalendarEvent = new()
            {
                Title = $"{ptoRequest.FirstName} {ptoRequest.LastName} PTO: {ptoRequest.StartDate}",
                StartDate = new DateTimeOffset(ptoRequest.StartDate),
                EndDate = new DateTimeOffset(ptoRequest.EndDate),
                Description = $"{ptoRequest.EmployeeNotes}",
                ShowAs = CalendarEventShowAs.Busy,
                Attendees = attendees
            };

            try
            {
                var eventId = await calendarService.CreateEventAsync(username, newCalendarEvent);
                await requestsService.AddEventToRequestAsync(eventId, ptoRequest.Id);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to create new Outlook event: {ex.Message}");
            }

            foreach (var file in form.Files)
            {
                var fileContent = new FileContent
                {
                    FileName = file.FileName,
                    ContentType = file.ContentType,
                };
                using (var ms = new MemoryStream())
                {
                    await file.CopyToAsync(ms);
                    fileContent.Bytes = ms.ToArray();
                }
                FileAttachmentViewModel attachment = await fileService.UploadAttachment(containerName, fileContent);
                await requestsService.AddAttachmentToRequestAsync(ptoRequest.Id, attachment.Id);
            }

            await emailService.SendNewRequestNotification(username, containerName, ptoRequest, user, supervisor);
            return Results.Created($"/pto/requests", ptoRequest);
        }

        public static async Task<IResult> UpdatePTORequest(IFileService fileService,
                                                           ICalendarService calendarService,
                                                           IRequestsService requestsService,
                                                           IEmployeesService employeesService,
                                                           ICurrentUserService currentUserService,
                                                           HttpRequest request)
        {
            var username = currentUserService.GetCurrentUser();
            var form = await request.ReadFormAsync();
            var formdata = form["request"].FirstOrDefault();
            if (string.IsNullOrEmpty(formdata))
                return Results.BadRequest("Request data not provided.");

            var newRequest = JsonSerializer.Deserialize<PTORequestViewModel>(formdata, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            var oldRequestResult = await requestsService.GetRequestByIdAsync(newRequest!.Id);
            if (oldRequestResult.IsFailure)
                return Results.NotFound(oldRequestResult.Error.Description);

            var oldRequest = oldRequestResult.Value;

            var authResult = await requestsService.CanUserAccessRequestAsync(oldRequest, username);
            if (authResult.IsFailure || !authResult.Value)
                return Results.Unauthorized();

            newRequest.StartDate = requestsService.RoundToNearestHalfHour(newRequest.StartDate);
            newRequest.EndDate = requestsService.RoundToNearestHalfHour(newRequest.EndDate);

            var holidaysResult = await requestsService.GetHolidaysAsDateTimeAsync();
            if (holidaysResult.IsFailure)
                return Results.Problem(holidaysResult.Error.Description);

            var workHoursResult = requestsService.CalculateWorkHours(newRequest.StartDate, newRequest.EndDate, holidaysResult.Value);
            if (workHoursResult.IsFailure)
                return Results.BadRequest(workHoursResult.Error.Description);

            newRequest.TotalHours = workHoursResult.Value;

            var userResult = await employeesService.GetEmployeeByIdOrUsernameAsync(username);
            if (userResult.IsFailure)
                return Results.NotFound(userResult.Error.Description);

            var user = userResult.Value;
            var supervisorResult = await employeesService.GetEmployeeByIdOrUsernameAsync(user.SupervisorNumber);
            var supervisor = supervisorResult.IsSuccess ? supervisorResult.Value : null;

            var updateResult = await requestsService.UpdateRequestAsync(oldRequest, newRequest);
            if (updateResult.IsFailure)
            {
                Console.WriteLine($"Failed to update PTO Request: {updateResult.Error.Description}");
                return Results.Problem(updateResult.Error.Description);
            }

            List<string> attendees = supervisor is not null ? [user.Email, supervisor.Email] : [user.Email];
            CalendarEvent newCalendarEvent = new()
            {
                Title = $"{newRequest.NameToString()} PTO: {newRequest.StartDate}",
                StartDate = new DateTimeOffset(newRequest.StartDate),
                EndDate = new DateTimeOffset(newRequest.EndDate),
                Description = $"{newRequest.EmployeeNotes}",
                ShowAs = CalendarEventShowAs.Tentative,
                Attendees = attendees
            };

            var eventIdResult = await requestsService.GetEventIdByRequestIdAsync(oldRequest.Id);
            if (eventIdResult.IsSuccess)
            {
                try
                {
                    await calendarService.UpdateEventAsync(username, eventIdResult.Value, newCalendarEvent);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to update Outlook event: {ex.Message}");
                }
            }

            var existingAttachmentsResult = await requestsService.GetAttachmentsByRequestIdAsync(newRequest.Id);
            var existingAttachments = existingAttachmentsResult.IsSuccess ? existingAttachmentsResult.Value : [];

            if (request.Form.Files.Any())
            {
                if (!existingAttachments.Any())
                {
                    foreach (var file in form.Files)
                    {
                        var fileContent = new FileContent
                        {
                            FileName = file.FileName,
                            ContentType = file.ContentType,
                        };
                        using (var ms = new MemoryStream())
                        {
                            await file.CopyToAsync(ms);
                            fileContent.Bytes = ms.ToArray();
                        }
                        FileAttachmentViewModel attachment = await fileService.UploadAttachment(containerName, fileContent);
                        await requestsService.AddAttachmentToRequestAsync(newRequest.Id, attachment.Id);
                    }
                }
                else
                {
                    var files = request.Form.Files.ToArray();
                    foreach (var file in files)
                    {
                        var fileContent = new FileContent
                        {
                            FileName = file.FileName,
                            ContentType = file.ContentType,
                        };
                        using (var ms = new MemoryStream())
                        {
                            await file.CopyToAsync(ms);
                            fileContent.Bytes = ms.ToArray();
                        }
                        FileAttachmentViewModel? exAttachment = existingAttachments.FirstOrDefault(x => x.FileName.ToUpper() == file.FileName.ToUpper());
                        if (exAttachment != null)
                        {
                            FileAttachmentViewModel? updatedAttachment = await fileService.UpdateAttachment(containerName, exAttachment!.Id, fileContent);
                            await requestsService.AddAttachmentToRequestAsync(newRequest.Id, updatedAttachment!.Id);
                        }
                        else
                        {
                            FileAttachmentViewModel attachment = await fileService.UploadAttachment(containerName, fileContent);
                            await requestsService.AddAttachmentToRequestAsync(newRequest.Id, attachment.Id);
                        }
                    }
                }
            }
            else
            {
                string[] existingFileNames = form["existingFileNames"]!;
                if (!existingFileNames.Any())
                    return Results.Ok(newRequest);

                var filesToRemove = existingAttachments.ToList();

                foreach (var existingFile in existingFileNames)
                {
                    FileAttachmentViewModel? exAttachment = existingAttachments.FirstOrDefault(x => x.FileName.ToUpper() == existingFile.ToUpper());
                    if (exAttachment != null)
                    {
                        filesToRemove.Remove(exAttachment);
                    }
                }

                foreach (FileAttachmentViewModel attachment in filesToRemove)
                {
                    await requestsService.RemoveAttachmentFromRequestAsync(newRequest.Id, attachment.Id);
                    await fileService.DeleteAttachment(containerName, attachment.Id);
                }
            }

            return Results.Ok(newRequest);
        }

        public static async Task<IResult> ApprovePTORequest(IRequestsService requestsService,
                                                            ICalendarService calendarService,
                                                            IEmployeesService employeesService,
                                                            ICurrentUserService currentUserService,
                                                            EmailService emailService,
                                                            [FromBody] PTORequestViewModel request)
        {
            var username = currentUserService.GetCurrentUser();

            var authResult = await requestsService.CanUserAccessRequestAsync(request, username);
            if (authResult.IsFailure || !authResult.Value)
                return Results.Unauthorized();

            var currentUserResult = await employeesService.GetEmployeeByIdOrUsernameAsync(username);
            if (currentUserResult.IsFailure)
                return Results.NotFound(currentUserResult.Error.Description);

            var currentUser = currentUserResult.Value;

            var approveResult = await requestsService.ApproveRequestAsync(request, request.ApprovedBy, request.ApprovedNotes ?? "");
            if (approveResult.IsFailure)
            {
                Console.WriteLine($"Failed to approve PTO Request: {approveResult.Error.Description}");
                return Results.Problem(approveResult.Error.Description);
            }

            var eventIdResult = await requestsService.GetEventIdByRequestIdAsync(request.Id);
            if (eventIdResult.IsSuccess)
            {
                try
                {
                    await calendarService.UpdateEventShowAsToBusyAsync(username, eventIdResult.Value);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to update event status: {ex.Message}");
                }
            }

            await emailService.SendApprovedRequestNotification(username, containerName, request, currentUser);
            return Results.Ok(request);
        }

        public static async Task<IResult> DenyPTORequest(IRequestsService requestsService,
                                                         ICalendarService calendarService,
                                                         IEmployeesService employeesService,
                                                         ICurrentUserService currentUserService,
                                                         EmailService emailService,
                                                         [FromBody] PTORequestViewModel request)
        {
            var username = currentUserService.GetCurrentUser();

            var authResult = await requestsService.CanUserAccessRequestAsync(request, username);
            if (authResult.IsFailure || !authResult.Value)
                return Results.Unauthorized();

            var currentUserResult = await employeesService.GetEmployeeByIdOrUsernameAsync(username);
            if (currentUserResult.IsFailure)
                return Results.NotFound(currentUserResult.Error.Description);

            var currentUser = currentUserResult.Value;

            var denyResult = await requestsService.DenyRequestAsync(request, request.DeletedBy, request.DeletedNotes ?? "");
            if (denyResult.IsFailure)
            {
                Console.WriteLine($"Failed to deny or delete PTO Request: {denyResult.Error.Description}");
                return Results.Problem(denyResult.Error.Description);
            }

            var eventIdResult = await requestsService.GetEventIdByRequestIdAsync(request.Id);
            if (eventIdResult.IsSuccess)
            {
                try
                {
                    await calendarService.DeleteEventAsync(username, eventIdResult.Value);
                    await requestsService.RemoveEventFromRequestAsync(eventIdResult.Value, request.Id);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to delete calendar event: {ex.Message}");
                }
            }

            if (request.DeletedNotes == "Deleted")
            {
                await emailService.SendDeletedRequestNotification(username, containerName, request, currentUser);
            }
            else
            {
                await emailService.SendDeniedRequestNotification(username, containerName, request, currentUser);
            }

            return Results.Ok();
        }

        public static async Task<IResult> GetHolidays(IRequestsService requestsService)
        {
            var holidaysResult = await requestsService.GetHolidaysAsync();
            return holidaysResult.Match(
                onSuccess: holidays => Results.Ok(holidays),
                onFailure: error => Results.Problem(error.Description));
        }

        public static async Task<IResult> AddAttendeeToEvent(IRequestsService requestsService,
                                                             IEmployeesService employeesService,
                                                             ICalendarService calendarService,
                                                             ICurrentUserService currentUserService,
                                                             [FromBody] PTORequestViewModel request)
        {
            var username = currentUserService.GetCurrentUser();

            var authResult = await requestsService.CanUserAccessRequestAsync(request, username);
            if (authResult.IsFailure || !authResult.Value)
                return Results.Unauthorized();

            var userResult = await employeesService.GetEmployeeByIdOrUsernameAsync(username);
            if (userResult.IsFailure)
                return Results.NotFound(userResult.Error.Description);

            var eventIdResult = await requestsService.GetEventIdByRequestIdAsync(request.Id);
            if (eventIdResult.IsFailure)
                return Results.NotFound(eventIdResult.Error.Description);

            await calendarService.AddAttendeeToEventAsync(username, eventIdResult.Value, userResult.Value.Email);

            return Results.Ok();
        }
    }
}
