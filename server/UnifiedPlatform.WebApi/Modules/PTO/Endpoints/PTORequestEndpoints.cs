using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Common.Models;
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

        public static async Task<IResult> GetPTORequestById(IRequestsService requestsService, ICurrentUserService currentUserService, int id, HttpContext httpContext)
        {
            var username = currentUserService.GetCurrentUser();
            PTORequestViewModel? request = await requestsService.GetRequestByIdAsync(id);
            if (request == null) { return Results.NotFound(); }

            bool authorized = await requestsService.CanUserAccessRequestAsync(request, username);
            if (!authorized) { return Results.Unauthorized(); }

            return Results.Ok(request);
        }

        public static async Task<IResult> GetAttachmentsById(IRequestsService requestsService, ICurrentUserService currentUserService, [FromRoute] int id, HttpContext httpContext)
        {
            var username = currentUserService.GetCurrentUser();

            PTORequestViewModel? request = await requestsService.GetRequestByIdAsync(id);
            if (request == null) { return Results.NotFound(); }

            bool authorized = await requestsService.CanUserAccessRequestAsync(request, username);
            if (!authorized) { return Results.Unauthorized(); }

            IEnumerable<FileAttachmentViewModel> attachments = await requestsService.GetAttachmentsByRequestIdAsync(id);
            return Results.Ok(attachments);
        }

        public static async Task<IResult> GetAllScheduledRequests(
            IRequestsService requestsService,
            IClaimsService claimsService,
            ICurrentUserService currentUserService,
            IEmployeesService employeesService,
             HttpContext httpContext)
        {
            var username = currentUserService.GetCurrentUser();

            var user = await employeesService.GetEmployeeByIdOrUsernameAsync(username);
            if (user == null) { return Results.Unauthorized(); }

            bool isAdmin = await claimsService.HasClaimAsync(username, "PTO_ADMIN");
            if (!isAdmin) { return Results.Unauthorized(); }

            IEnumerable<PTORequestViewModel> requests = await requestsService.GetAllScheduledRequestsAsync();
            return Results.Ok(requests);
        }

        public static async Task<IResult> GetApprovedUpcomingEmployeesRequests(IRequestsService requestsService, ICurrentUserService currentUserService, [FromBody] string[] ids, HttpContext httpContext)
        {
            var username = currentUserService.GetCurrentUser();

            IEnumerable<PTORequestViewModel> requests = await requestsService.GetApprovedUpcomingEmployeesRequestsAsync(ids);
            if (requests.Any())
            {
                bool authorized = await requestsService.CanUserAccessRequestAsync(requests.First(), username);
                if (!authorized) { return Results.Unauthorized(); }
            }

            return Results.Ok(requests);
        }

        public static async Task<IResult> GetPendingUpcomingEmployeesRequests(IRequestsService requestsService, ICurrentUserService currentUserService, [FromBody] string[] ids, HttpContext httpContext)
        {
            var username = currentUserService.GetCurrentUser();

            IEnumerable<PTORequestViewModel> requests = await requestsService.GetPendingUpcomingEmployeesRequestsAsync(ids);
            if (requests.Any())
            {
                bool authorized = await requestsService.CanUserAccessRequestAsync(requests.First(), username);
                if (!authorized) { return Results.Unauthorized(); }
            }

            return Results.Ok(requests);
        }

        public static async Task<IResult> GetApprovedUpcomingEmployeeRequests(IRequestsService requestsService, ICurrentUserService currentUserService, string id, HttpContext httpContext)
        {
            var username = currentUserService.GetCurrentUser();

            IEnumerable<PTORequestViewModel> requests = await requestsService.GetApprovedUpcomingEmployeeRequestsAsync(id);
            if (requests.Any())
            {
                bool authorized = await requestsService.CanUserAccessRequestAsync(requests.First(), username);
                if (!authorized) { return Results.Unauthorized(); }
            }

            return Results.Ok(requests);
        }

        public static async Task<IResult> GetPendingUpcomingEmployeeRequests(IRequestsService requestsService, ICurrentUserService currentUserService, string id, HttpContext httpContext)
        {
            var username = currentUserService.GetCurrentUser();

            IEnumerable<PTORequestViewModel> requests = await requestsService.GetPendingUpcomingEmployeeRequestsAsync(id);
            if (requests.Any())
            {
                bool authorized = await requestsService.CanUserAccessRequestAsync(requests.First(), username);
                if (!authorized) { return Results.Unauthorized(); }
            }

            return Results.Ok(requests);
        }

        public static async Task<IResult> GetPTOUsedYTD(IRequestsService requestsService, ICurrentUserService currentUserService, HttpContext httpContext, string id)
        {
            var username = currentUserService.GetCurrentUser();

            IEnumerable<PTOHistory> histories = await requestsService.GetPTOUsedYTDAsync(id);
            if (histories.Any())
            {
                bool authorized = await requestsService.CanUserAccessRequestAsync(histories.First(), username);
                if (!authorized) { return Results.Unauthorized(); }
            }

            return Results.Ok(histories);
        }

        public static async Task<IResult> GetPTOUsedYTDs(IRequestsService requestsService, ICurrentUserService currentUserService, HttpContext httpContext, [FromBody] string[] ids)
        {
            var username = currentUserService.GetCurrentUser();

            IEnumerable<PTOHistory> histories = await requestsService.GetPTOUsedYTDsAsync(ids);
            if (histories.Any())
            {
                bool authorized = await requestsService.CanUserAccessRequestAsync(histories.First(), username);
                if (!authorized) { return Results.Unauthorized(); }
            }

            return Results.Ok(histories);
        }

        public static async Task<IResult> AddPTORequest(IFileService fileService,
                                                        ICalendarService calendarService,
                                                        IEmployeesService employeesService,
                                                        IRequestsService requestsService,
                                                        ICurrentUserService currentUserService,
                                                        EmailService emailService,
                                                        HttpContext httpContext,
                                                        HttpRequest request)
        {
            var username = currentUserService.GetCurrentUser();
            var form = await request.ReadFormAsync();
            var formdata = form["request"].FirstOrDefault();
            if (string.IsNullOrEmpty(formdata)) { return Results.BadRequest("Request data not provided."); }
            var ptoRequest = JsonSerializer.Deserialize<PtoRequest>(formdata, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            ptoRequest!.StartDate = requestsService.RoundToNearestHalfHour(ptoRequest.StartDate);
            ptoRequest.EndDate = requestsService.RoundToNearestHalfHour(ptoRequest.EndDate);
            HashSet<DateTime> holidays = await requestsService.GetHolidaysAsDateTimeAsync();
            ptoRequest.TotalHours = requestsService.CalculateWorkHours(ptoRequest.StartDate, ptoRequest.EndDate, holidays);

            try
            {
                await requestsService.AddRequestAsync(ptoRequest);
            }
            catch (Exception ex)
            {
                // TODO: logging
                Console.WriteLine("Failed to create new PTO Request", ex);
            }

            PTOEmployee? user = await employeesService.GetEmployeeByIdOrUsernameAsync(username);
            PTOEmployee? supervisor = await employeesService.GetEmployeeByIdOrUsernameAsync(user!.SupervisorNumber);
            List<string> attendees = new List<string>() { user.Email, supervisor!.Email };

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
                // TODO: logging
                Console.WriteLine("Failed to create new Outlook event", ex);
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
            return Results.Created($"/pto/requests", ptoRequest);
        }

        public static async Task<IResult> UpdatePTORequest(IFileService fileService,
                                                           ICalendarService calendarService,
                                                           IRequestsService requestsService,
                                                           IEmployeesService employeesService,
                                                           ICurrentUserService currentUserService,
                                                           HttpRequest request,
                                                           HttpContext httpContext)
        {
            var username = currentUserService.GetCurrentUser();
            var form = await request.ReadFormAsync();
            var formdata = form["request"].FirstOrDefault();
            if (string.IsNullOrEmpty(formdata)) { return Results.BadRequest("Request data not provided."); }
            var newRequest = JsonSerializer.Deserialize<PTORequestViewModel>(formdata, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            PTORequestViewModel? oldRequest = await requestsService.GetRequestByIdAsync(newRequest!.Id);
            if (oldRequest == null) { return Results.NotFound(); }

            bool authorized = await requestsService.CanUserAccessRequestAsync(oldRequest, username);
            if (!authorized) { return Results.Unauthorized(); }

            newRequest.StartDate = requestsService.RoundToNearestHalfHour(newRequest.StartDate);
            newRequest.EndDate = requestsService.RoundToNearestHalfHour(newRequest.EndDate);
            HashSet<DateTime> holidays = await requestsService.GetHolidaysAsDateTimeAsync();
            newRequest.TotalHours = requestsService.CalculateWorkHours(newRequest.StartDate, newRequest.EndDate, holidays);

            PTOEmployee? user = await employeesService.GetEmployeeByIdOrUsernameAsync(username);
            PTOEmployee? supervisor = await employeesService.GetEmployeeByIdOrUsernameAsync(user!.SupervisorNumber);

            try
            {
                await requestsService.UpdateRequestAsync(oldRequest, newRequest);
            }
            catch (Exception ex)
            {
                // TODO: logging
                Console.WriteLine("Failed to update PTO Request", ex);
            }

            List<string> attendees = new List<string>() { user.Email, supervisor!.Email };
            CalendarEvent newCalendarEvent = new()
            {
                Title = $"{newRequest.NameToString()} PTO: {newRequest.StartDate}",
                StartDate = new DateTimeOffset(newRequest.StartDate),
                EndDate = new DateTimeOffset(newRequest.EndDate),
                Description = $"{newRequest.EmployeeNotes}",
                ShowAs = CalendarEventShowAs.Tentative,
                Attendees = attendees
            };

            try
            {
                string eventId = await requestsService.GetEventIdByRequestIdAsync(oldRequest.Id);
                await calendarService.UpdateEventAsync(username, eventId, newCalendarEvent);
            }
            catch (Exception ex)
            {
                // TODO: logging
                Console.WriteLine("Failed to update Outlook event", ex);
            }

            IEnumerable<FileAttachmentViewModel> existingAttachments = await requestsService.GetAttachmentsByRequestIdAsync(newRequest.Id);

            if (request.Form.Files.Count() > 0)
            {
                if (existingAttachments.Count() == 0)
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
                if (existingFileNames.Count() == 0) { return Results.Ok(newRequest); }

                var filesToRemove = new List<FileAttachmentViewModel>();
                filesToRemove.AddRange(existingAttachments);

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
                                                            [FromBody] PTORequestViewModel request,
                                                            HttpContext httpContext)
        {
            var username = currentUserService.GetCurrentUser();

            bool authorized = await requestsService.CanUserAccessRequestAsync(request, username);
            if (!authorized) { return Results.Unauthorized(); }

            var currentUser = await employeesService.GetEmployeeByIdOrUsernameAsync(username);
            if (currentUser == null) { return Results.NotFound(); }

            try
            {
                await requestsService.ApproveRequestAsync(request, request.ApprovedBy, request.ApprovedNotes ?? "");
            }
            catch (Exception ex)
            {
                // TODO: logging
                Console.WriteLine("Failed to approve PTO Request", ex);
            }

            try
            {
                var eventId = await requestsService.GetEventIdByRequestIdAsync(request.Id);
                await calendarService.UpdateEventShowAsToBusyAsync(username, eventId);
            }
            catch (Exception ex)
            {
                // TODO: logging
                Console.WriteLine("Failed to update event status.", ex);
            }

            await emailService.SendApprovedRequestNotification(username, containerName, request, currentUser);
            return Results.Ok(request);
        }

        public static async Task<IResult> DenyPTORequest(IRequestsService requestsService,
                                                         ICalendarService calendarService,
                                                         IEmployeesService employeesService,
                                                         ICurrentUserService currentUserService,
                                                         EmailService emailService,
                                                         [FromBody] PTORequestViewModel request,
                                                         HttpContext httpContext)
        {
            var username = currentUserService.GetCurrentUser();

            bool authorized = await requestsService.CanUserAccessRequestAsync(request, username);
            if (!authorized) { return Results.Unauthorized(); }

            var currentUser = await employeesService.GetEmployeeByIdOrUsernameAsync(username);
            if (currentUser == null) { return Results.NotFound(); }

            try
            {
                await requestsService.DenyRequestAsync(request, request.DeletedBy, request.DeletedNotes ?? "");
            }
            catch (Exception ex)
            {
                // TODO: logging
                Console.WriteLine("Failed to deny or delete PTO Request", ex);
            }

            try
            {
                string eventId = await requestsService.GetEventIdByRequestIdAsync(request.Id);
                await calendarService.DeleteEventAsync(username, eventId);
                await requestsService.RemoveEventFromRequestAsync(eventId, request.Id);
            }
            catch (Exception ex)
            {
                // TODO: logging
                Console.Write(ex);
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
            IEnumerable<PtoHoliday> holidays = await requestsService.GetHolidaysAsync();
            return Results.Ok(holidays);
        }

        public static async Task<IResult> AddAttendeeToEvent(IRequestsService requestsService,
                                                             IEmployeesService employeesService,
                                                             ICalendarService calendarService,
                                                             ICurrentUserService currentUserService,
                                                             [FromBody] PTORequestViewModel request,
                                                             HttpContext httpContext)
        {
            var username = currentUserService.GetCurrentUser();

            bool authorized = await requestsService.CanUserAccessRequestAsync(request, username);
            if (!authorized) { return Results.Unauthorized(); }

            var user = await employeesService.GetEmployeeByIdOrUsernameAsync(username);
            if (user == null) { return Results.NotFound(); }

            var eventId = await requestsService.GetEventIdByRequestIdAsync(request.Id);
            await calendarService.AddAttendeeToEventAsync(username, eventId, user.Email);

            return Results.Ok();
        }
    }
}
