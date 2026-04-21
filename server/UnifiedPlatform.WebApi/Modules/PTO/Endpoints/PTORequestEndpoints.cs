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
                return requestResult.Error.ToProblemResult(StatusCodes.Status404NotFound);

            var authResult = await requestsService.CanUserAccessRequestAsync(requestResult.Value, username);
            if (authResult.IsFailure || !authResult.Value)
                return Error.Unauthorized().ToProblemResult(StatusCodes.Status401Unauthorized);

            return Results.Ok(requestResult.Value);
        }

        public static async Task<IResult> GetAttachmentsById(IRequestsService requestsService, ICurrentUserService currentUserService, [FromRoute] int id)
        {
            var username = currentUserService.GetCurrentUser();

            var requestResult = await requestsService.GetRequestByIdAsync(id);
            if (requestResult.IsFailure)
                return requestResult.Error.ToProblemResult(StatusCodes.Status404NotFound);

            var authResult = await requestsService.CanUserAccessRequestAsync(requestResult.Value, username);
            if (authResult.IsFailure || !authResult.Value)
                return Error.Unauthorized().ToProblemResult(StatusCodes.Status401Unauthorized);

            var attachmentsResult = await requestsService.GetAttachmentsByRequestIdAsync(id);
            return attachmentsResult.Match(
                onSuccess: attachments => Results.Ok(attachments),
                onFailure: error => error.ToProblemResult());
        }

        public static async Task<IResult> GetAllUpcomingRequests(
            IRequestsService requestsService,
            IClaimsService claimsService,
            ICurrentUserService currentUserService,
            IEmployeesService employeesService,
            string[] ids)
        {
            var isDirectorResult = await employeesService.EmployeeIsDirectorAsync(currentUserService.GetCurrentUser());
            if (isDirectorResult.IsFailure)
                return isDirectorResult.Error.ToProblemResult(StatusCodes.Status404NotFound);

            if (!isDirectorResult.Value)
            {
                var isAdminResult = await claimsService.HasClaimAsync(currentUserService.GetCurrentUser(), "PTO_ADMIN");
                if (!isAdminResult)
                    return Error.Unauthorized().ToProblemResult(StatusCodes.Status401Unauthorized);
            }

            var requestsResult = await requestsService.GetAllUpcomingEmployeesRequestsAsync(ids);
            return requestsResult.Match(
                onSuccess: requests => Results.Ok(requests),
                onFailure: error => error.ToProblemResult());
        }

        public static async Task<IResult> GetApprovedUpcomingEmployeesRequests(IRequestsService requestsService, ICurrentUserService currentUserService, [FromBody] PTOEmployee.PTOEmployeeIdsRequestViewModel request)
        {
            var username = currentUserService.GetCurrentUser();

            var requestsResult = await requestsService.GetApprovedUpcomingEmployeesRequestsAsync(request.Ids);
            if (requestsResult.IsFailure)
                return requestsResult.Error.ToProblemResult(StatusCodes.Status400BadRequest);

            var requests = requestsResult.Value;
            if (requests.Any() && !await HasAnyRequestAccessAsync(requestsService, requests, username, request.Scope))
            {
                return Error.Forbidden().ToProblemResult(StatusCodes.Status403Forbidden);
            }

            return Results.Ok(requests);
        }

        public static async Task<IResult> GetPendingUpcomingEmployeesRequests(IRequestsService requestsService, ICurrentUserService currentUserService, [FromBody] PTOEmployee.PTOEmployeeIdsRequestViewModel request)
        {
            var username = currentUserService.GetCurrentUser();

            var requestsResult = await requestsService.GetPendingUpcomingEmployeesRequestsAsync(request.Ids);
            if (requestsResult.IsFailure)
                return requestsResult.Error.ToProblemResult(StatusCodes.Status400BadRequest);

            var requests = requestsResult.Value;
            if (requests.Any() && !await HasAnyRequestAccessAsync(requestsService, requests, username, request.Scope))
            {
                return Error.Forbidden().ToProblemResult(StatusCodes.Status403Forbidden);
            }

            return Results.Ok(requests);
        }

        public static async Task<IResult> GetPTOUsedYTDs(IRequestsService requestsService, ICurrentUserService currentUserService, [FromBody] PTOEmployee.PTOEmployeeIdsRequestViewModel request)
        {
            var username = currentUserService.GetCurrentUser();

            var historiesResult = await requestsService.GetPTOUsedYTDsAsync(request.Ids);
            if (historiesResult.IsFailure)
                return historiesResult.Error.ToProblemResult(StatusCodes.Status400BadRequest);

            var histories = historiesResult.Value;
            if (histories.Any() && !await HasAnyHistoryAccessAsync(requestsService, histories, username, request.Scope))
            {
                return Error.Forbidden().ToProblemResult(StatusCodes.Status403Forbidden);
            }

            return Results.Ok(histories);
        }

        public static async Task<IResult> AddPTORequest(IFileService fileService,
                                                        ICalendarService calendarService,
                                                        IEmployeesService employeesService,
                                                        IRequestsService requestsService,
                                                        ICurrentUserService currentUserService,
                                                        IHostEnvironment environment,
                                                        EmailService emailService,
                                                        HttpRequest request)
        {
            var username = currentUserService.GetCurrentUser();
            var form = await request.ReadFormAsync();
            var formdata = form["request"].FirstOrDefault();
            if (string.IsNullOrEmpty(formdata))
                return Error.Validation("Request data not provided.").ToProblemResult();
            var createOutlookEvent = true;
            if (bool.TryParse(form["createOutlookEvent"].FirstOrDefault(), out var parsedCreateOutlookEvent))
            {
                createOutlookEvent = parsedCreateOutlookEvent;
            }

            var requestResult = TryDeserializeRequest<PtoRequest>(formdata);
            if (requestResult.IsFailure)
                return requestResult.Error.ToProblemResult(StatusCodes.Status400BadRequest);
            var ptoRequest = requestResult.Value;

            ptoRequest.StartDate = requestsService.RoundToNearestHalfHour(ptoRequest.StartDate);
            ptoRequest.EndDate = requestsService.RoundToNearestHalfHour(ptoRequest.EndDate);

            var holidaysResult = await requestsService.GetHolidaysAsDateTimeAsync();
            if (holidaysResult.IsFailure)
                return holidaysResult.Error.ToProblemResult();

            var workHoursResult = await requestsService.CalculateWorkHoursAsync(ptoRequest.StartDate, ptoRequest.EndDate, holidaysResult.Value);
            if (workHoursResult.IsFailure)
                return workHoursResult.Error.ToProblemResult(StatusCodes.Status400BadRequest);

            ptoRequest.TotalHours = workHoursResult.Value;

            var addResult = await requestsService.AddRequestAsync(ptoRequest);
            if (addResult.IsFailure)
            {
                Console.WriteLine($"Failed to create new PTO Request: {addResult.Error.Description}");
                return addResult.Error.ToProblemResult();
            }

            var userResult = await employeesService.GetEmployeeByIdOrUsernameAsync(username);
            if (userResult.IsFailure)
                return userResult.Error.ToProblemResult(StatusCodes.Status404NotFound);

            var user = userResult.Value;
            var supervisorResult = await employeesService.GetEmployeeByIdOrUsernameAsync(user.SupervisorNumber);
            if (supervisorResult.IsFailure)
                return supervisorResult.Error.ToProblemResult(StatusCodes.Status404NotFound);

            var supervisor = supervisorResult.Value;

            List<string> attendees = new() { user.Email };
            if (!environment.IsDevelopment())
            {
                attendees.Add(supervisor.Email);
            }

            if (createOutlookEvent)
            {
                CalendarEvent newCalendarEvent = CreatePtoCalendarEvent(
                    requestsService: requestsService,
                    title: $"{ptoRequest.FirstName} {ptoRequest.LastName} PTO: {DateTimeOffset.FromUnixTimeMilliseconds(ptoRequest.StartDate):d}",
                    startDate: DateTimeOffset.FromUnixTimeMilliseconds(ptoRequest.StartDate),
                    endDate: DateTimeOffset.FromUnixTimeMilliseconds(ptoRequest.EndDate),
                    description: ptoRequest.EmployeeNotes,
                    attendees: attendees,
                    showAs: CalendarEventShowAs.Free);

                try
                {
                    var eventId = await calendarService.CreateEventAsync(username, newCalendarEvent);
                    await requestsService.AddEventToRequestAsync(eventId, ptoRequest.Id);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to create new Outlook event: {ex.Message}");
                }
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
                FileAttachmentViewModel attachment = await fileService.UploadAttachment(containerName, fileContent, null);
                await requestsService.AddAttachmentToRequestAsync(ptoRequest.Id, attachment.Id);
            }

            await emailService.SendNewRequestNotification(username, containerName, ptoRequest, user, supervisor);

            var createdRequestResult = await requestsService.GetRequestByIdAsync(ptoRequest.Id);
            if (createdRequestResult.IsFailure)
                return createdRequestResult.Error.ToProblemResult();

            return Results.Created($"/pto/requests/{ptoRequest.Id}", createdRequestResult.Value);
        }

        public static async Task<IResult> UpdatePTORequest(IFileService fileService,
                                                           ICalendarService calendarService,
                                                           IRequestsService requestsService,
                                                           IEmployeesService employeesService,
                                                           ICurrentUserService currentUserService,
                                                           IHostEnvironment environment,
                                                           HttpRequest request)
        {
            var username = currentUserService.GetCurrentUser();
            var form = await request.ReadFormAsync();
            var formdata = form["request"].FirstOrDefault();
            if (string.IsNullOrEmpty(formdata))
                return Error.Validation("Request data not provided.").ToProblemResult();

            var requestResult = TryDeserializeRequest<PTORequestViewModel>(formdata);
            if (requestResult.IsFailure)
                return requestResult.Error.ToProblemResult(StatusCodes.Status400BadRequest);
            var newRequest = requestResult.Value;

            var oldRequestResult = await requestsService.GetRequestByIdAsync(newRequest.Id);
            if (oldRequestResult.IsFailure)
                return oldRequestResult.Error.ToProblemResult(StatusCodes.Status404NotFound);

            var oldRequest = oldRequestResult.Value;

            var authResult = await requestsService.CanUserAccessRequestAsync(oldRequest, username);
            if (authResult.IsFailure || !authResult.Value)
                return Error.Unauthorized().ToProblemResult(StatusCodes.Status401Unauthorized);

            newRequest.StartDate = requestsService.RoundToNearestHalfHour(newRequest.StartDate);
            newRequest.EndDate = requestsService.RoundToNearestHalfHour(newRequest.EndDate);

            var holidaysResult = await requestsService.GetHolidaysAsDateTimeAsync();
            if (holidaysResult.IsFailure)
                return holidaysResult.Error.ToProblemResult();

            var workHoursResult = await requestsService.CalculateWorkHoursAsync(newRequest.StartDate, newRequest.EndDate, holidaysResult.Value);
            if (workHoursResult.IsFailure)
                return workHoursResult.Error.ToProblemResult(StatusCodes.Status400BadRequest);

            newRequest.TotalHours = workHoursResult.Value;

            var userResult = await employeesService.GetEmployeeByIdOrUsernameAsync(username);
            if (userResult.IsFailure)
                return userResult.Error.ToProblemResult(StatusCodes.Status404NotFound);

            var user = userResult.Value;
            var supervisorResult = await employeesService.GetEmployeeByIdOrUsernameAsync(user.SupervisorNumber);
            var supervisor = supervisorResult.IsSuccess ? supervisorResult.Value : null;

            var updateResult = await requestsService.UpdateRequestAsync(oldRequest, newRequest);
            if (updateResult.IsFailure)
            {
                Console.WriteLine($"Failed to update PTO Request: {updateResult.Error.Description}");
                return updateResult.Error.ToProblemResult();
            }

            List<string> attendees = new() { user.Email };
            if (!environment.IsDevelopment() && supervisor is not null)
            {
                attendees.Add(supervisor.Email);
            }

            CalendarEvent newCalendarEvent = CreatePtoCalendarEvent(
                requestsService: requestsService,
                title: $"{newRequest.NameToString()} PTO: {DateTimeOffset.FromUnixTimeMilliseconds(newRequest.StartDate):d}",
                startDate: DateTimeOffset.FromUnixTimeMilliseconds(newRequest.StartDate),
                endDate: DateTimeOffset.FromUnixTimeMilliseconds(newRequest.EndDate),
                description: newRequest.EmployeeNotes,
                attendees: attendees,
                showAs: CalendarEventShowAs.Free);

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
                        FileAttachmentViewModel attachment = await fileService.UploadAttachment(containerName, fileContent, null);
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
                            FileAttachmentViewModel? updatedAttachment = await fileService.UpdateAttachment(containerName, exAttachment!.Id, fileContent, null);
                            await requestsService.AddAttachmentToRequestAsync(newRequest.Id, updatedAttachment!.Id);
                        }
                        else
                        {
                            FileAttachmentViewModel attachment = await fileService.UploadAttachment(containerName, fileContent, null);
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
                return Error.Unauthorized().ToProblemResult(StatusCodes.Status401Unauthorized);

            var currentUserResult = await employeesService.GetEmployeeByIdOrUsernameAsync(username);
            if (currentUserResult.IsFailure)
                return currentUserResult.Error.ToProblemResult(StatusCodes.Status404NotFound);

            var currentUser = currentUserResult.Value;

            var approveResult = await requestsService.ApproveRequestAsync(request, request.ApprovedBy, request.ApprovedNotes ?? "");
            if (approveResult.IsFailure)
            {
                Console.WriteLine($"Failed to approve PTO Request: {approveResult.Error.Description}");
                return approveResult.Error.ToProblemResult();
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

            var existingRequestResult = await requestsService.GetRequestByIdAsync(request.Id);
            if (existingRequestResult.IsFailure)
                return existingRequestResult.Error.ToProblemResult(StatusCodes.Status404NotFound);

            var existingRequest = existingRequestResult.Value;

            var authResult = await requestsService.CanUserAccessRequestAsync(existingRequest, username);
            if (authResult.IsFailure || !authResult.Value)
                return Error.Unauthorized().ToProblemResult(StatusCodes.Status401Unauthorized);

            var currentUserResult = await employeesService.GetEmployeeByIdOrUsernameAsync(username);
            if (currentUserResult.IsFailure)
                return currentUserResult.Error.ToProblemResult(StatusCodes.Status404NotFound);

            var currentUser = currentUserResult.Value;

            if (existingRequest.IsApproved &&
                string.Equals(request.DeletedNotes, "Deleted", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(existingRequest.EmployeeNumber, currentUser.EmployeeNumber, StringComparison.OrdinalIgnoreCase))
            {
                return Error.Forbidden().ToProblemResult(StatusCodes.Status403Forbidden);
            }

            existingRequest.DeletedBy = request.DeletedBy;
            existingRequest.DeletedDate = request.DeletedDate;
            existingRequest.DeletedNotes = request.DeletedNotes;

            var denyResult = await requestsService.DenyRequestAsync(existingRequest, existingRequest.DeletedBy, existingRequest.DeletedNotes ?? "");
            if (denyResult.IsFailure)
            {
                Console.WriteLine($"Failed to deny or delete PTO Request: {denyResult.Error.Description}");
                return denyResult.Error.ToProblemResult();
            }

            var eventIdResult = await requestsService.GetEventIdByRequestIdAsync(existingRequest.Id);
            if (eventIdResult.IsSuccess)
            {
                try
                {
                    await calendarService.DeleteEventAsync(username, eventIdResult.Value);
                    await requestsService.RemoveEventFromRequestAsync(eventIdResult.Value, existingRequest.Id);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to delete calendar event: {ex.Message}");
                }
            }

            if (string.Equals(existingRequest.DeletedNotes, "Deleted", StringComparison.OrdinalIgnoreCase))
            {
                await emailService.SendDeletedRequestNotification(username, containerName, existingRequest, currentUser);
            }
            else
            {
                await emailService.SendDeniedRequestNotification(username, containerName, existingRequest, currentUser);
            }

            return Results.Ok();
        }

        public static async Task<IResult> GetHolidays(IRequestsService requestsService)
        {
            var holidaysResult = await requestsService.GetHolidaysAsync();
            return holidaysResult.Match(
                onSuccess: holidays => Results.Ok(holidays),
                onFailure: error => error.ToProblemResult());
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
                return Error.Unauthorized().ToProblemResult(StatusCodes.Status401Unauthorized);

            var userResult = await employeesService.GetEmployeeByIdOrUsernameAsync(username);
            if (userResult.IsFailure)
                return userResult.Error.ToProblemResult(StatusCodes.Status404NotFound);

            var requestOwnerResult = await employeesService.GetEmployeeByIdOrUsernameAsync(request.EmployeeNumber);
            if (requestOwnerResult.IsFailure)
                return requestOwnerResult.Error.ToProblemResult(StatusCodes.Status404NotFound);
            string eventOwnerIdentity = requestOwnerResult.Value.Email.Split("@")[0];
            var eventIdResult = await requestsService.GetEventIdByRequestIdAsync(request.Id);
            if (eventIdResult.IsFailure)
            {
                var attendees = new List<string> { userResult.Value.Email };
                var eventDetails = CreatePtoCalendarEvent(
                    requestsService: requestsService,
                    title: $"{request.NameToString()} PTO: {DateTimeOffset.FromUnixTimeMilliseconds(request.StartDate):d}",
                    startDate: DateTimeOffset.FromUnixTimeMilliseconds(request.StartDate),
                    endDate: DateTimeOffset.FromUnixTimeMilliseconds(request.EndDate),
                    description: request.EmployeeNotes,
                    attendees: attendees,
                    showAs: request.IsApproved ? CalendarEventShowAs.Busy : CalendarEventShowAs.Free);

                try
                {
                    var createdEventId = await calendarService.CreateEventAsync(eventOwnerIdentity, eventDetails);
                    var mapResult = await requestsService.AddEventToRequestAsync(createdEventId, request.Id);
                    if (mapResult.IsFailure)
                        return mapResult.Error.ToProblemResult();

                    return Results.Ok("No existing event was found. New event created and attendee added successfully");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to create Outlook event on demand: {ex.Message}");
                    return Error.Internal("Failed to create Outlook event.").ToProblemResult();
                }
            }

            var addAttendeeResult = await calendarService.AddAttendeeToEventAsync(username, eventIdResult.Value, userResult.Value.Email);

            return addAttendeeResult.Match(
                onSuccess: () => Results.Ok("Attendee added successfully"),
                onFailure: error => error.Code switch
                {
                    "NotFound" => error.ToProblemResult(StatusCodes.Status404NotFound),
                    "Validation" => error.ToProblemResult(StatusCodes.Status400BadRequest),
                    "GraphAPI" => error.ToProblemResult(),
                    "Internal" => error.ToProblemResult(),
                    _ => error.ToProblemResult()
                });
        }


        private static async Task<bool> HasAnyRequestAccessAsync(
            IRequestsService requestsService,
            IEnumerable<PTORequestViewModel> requests,
            string username,
            string scope)
        {
            var normalizedScope = string.IsNullOrWhiteSpace(scope) ? "self" : scope.ToLowerInvariant();
            if (normalizedScope == "director")
            {
                var requestedEmployees = requests.Select(x => x.EmployeeNumber);
                var authResult = await requestsService.CanDirectorAccessEmployeesAsync(requestedEmployees, username);
                return authResult.IsSuccess && authResult.Value;
            }

            var uniqueRequests = requests
                .Where(x => !string.IsNullOrWhiteSpace(x.EmployeeNumber))
                .GroupBy(x => x.EmployeeNumber, StringComparer.OrdinalIgnoreCase)
                .Select(x => x.First());

            foreach (var ptoRequest in uniqueRequests)
            {
                var authResult = await CheckRequestAccessByScopeAsync(requestsService, ptoRequest, username, normalizedScope);
                if (authResult.IsSuccess && authResult.Value)
                    return true;
            }

            return false;
        }

        private static async Task<bool> HasAnyHistoryAccessAsync(
            IRequestsService requestsService,
            IEnumerable<PTOHistory> histories,
            string username,
            string scope)
        {
            var normalizedScope = string.IsNullOrWhiteSpace(scope) ? "self" : scope.ToLowerInvariant();
            if (normalizedScope == "director")
            {
                var requestedEmployees = histories.Select(x => x.EmployeeNumber);
                var authResult = await requestsService.CanDirectorAccessEmployeesAsync(requestedEmployees, username);
                return authResult.IsSuccess && authResult.Value;
            }

            var uniqueHistories = histories
                .Where(x => !string.IsNullOrWhiteSpace(x.EmployeeNumber))
                .GroupBy(x => x.EmployeeNumber, StringComparer.OrdinalIgnoreCase)
                .Select(x => x.First());

            foreach (var history in uniqueHistories)
            {
                var authResult = await CheckHistoryAccessByScopeAsync(requestsService, history, username, normalizedScope);
                if (authResult.IsSuccess && authResult.Value)
                    return true;
            }

            return false;
        }

        private static Task<Result<bool>> CheckRequestAccessByScopeAsync(
            IRequestsService requestsService,
            PTORequestViewModel ptoRequest,
            string username,
            string scope)
        {
            return scope switch
            {
                "team" => requestsService.CanUserAccessTeamRequestAsync(ptoRequest, username),
                _ => requestsService.CanUserAccessRequestAsync(ptoRequest, username),
            };
        }

        private static Task<Result<bool>> CheckHistoryAccessByScopeAsync(
            IRequestsService requestsService,
            PTOHistory history,
            string username,
            string scope)
        {
            return scope switch
            {
                "team" => requestsService.CanUserAccessTeamHistoryAsync(history, username),
                _ => requestsService.CanUserAccessHistoryAsync(history, username),
            };
        }

        private static CalendarEvent CreatePtoCalendarEvent(
            IRequestsService requestsService,
            string title,
            DateTimeOffset startDate,
            DateTimeOffset endDate,
            string? description,
            List<string> attendees,
            CalendarEventShowAs showAs)
        {
            var isAllDay = requestsService.IsEventAllDay(startDate, endDate);

            return new CalendarEvent
            {
                Title = title,
                StartDate = startDate,
                EndDate = endDate,
                Description = description,
                ShowAs = showAs,
                Attendees = attendees,
                IsAllDay = isAllDay
            };
        }

        private static Result<T> TryDeserializeRequest<T>(string serializedRequest) where T : class
        {
            try
            {
                var request = JsonSerializer.Deserialize<T>(
                    serializedRequest,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                return request is null
                    ? Result<T>.Failure(Error.Validation("Request data could not be parsed."))
                    : Result<T>.Success(request);
            }
            catch (JsonException)
            {
                return Result<T>.Failure(Error.Validation("Request data is invalid."));
            }
        }
    }
}
