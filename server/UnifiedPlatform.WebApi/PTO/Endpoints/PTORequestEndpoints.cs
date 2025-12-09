using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Files.Services;
using UnifiedPlatform.WebApi.Files.ViewModels;
using UnifiedPlatform.WebApi.PTO.Services;
using UnifiedPlatform.WebApi.PTO.ViewModels;

namespace UnifiedPlatform.WebApi.PTO.Endpoints
{
    public static class PTORequestEndpoints
    {
        public static void AddPTORequestEndpoints(this WebApplication app)
        {
            app.MapGet("/pto/requests/{id}", GetPTORequestById)
               .WithName("GetPTORequestById")
               .Produces<PTORequest>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapGet("/pto/requests/attachments/{id}", GetAttachmentsById)
               .WithName("GetAttachmentsById")
               .Produces<IEnumerable<FileAttachmentViewModel>>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapGet("/pto/requests", GetAllScheduledRequests)
               .WithName("GetAllScheduledRequests")
               .Produces<IEnumerable<PTORequest>>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapGet("/pto/requests/approved/{id}", GetApprovedUpcomingEmployeeRequests)
               .WithName("GetApprovedUpcomingEmployeeRequests")
               .Produces<IEnumerable<PTORequest>>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapGet("/pto/requests/pending/{id}", GetPendingUpcomingEmployeeRequests)
               .WithName("GetPendingUpcomingEmployeeRequests")
               .Produces<IEnumerable<PTORequest>>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapPost("/pto/requests/approved", GetApprovedUpcomingEmployeesRequests)
               .WithName("GetApprovedUpcomingEmployeesRequests")
               .Produces<IEnumerable<PTORequest>>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapPost("/pto/requests/pending", GetPendingUpcomingEmployeesRequests)
               .WithName("GetPendingUpcomingEmployeesRequests")
               .Produces<IEnumerable<PTORequest>>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapGet("/pto/requests/ytd/{id}", GetPTOUsedYTD)
               .WithName("GetPTOUsedYTD")
               .Produces<IEnumerable<PTOHistory>>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapPost("/pto/requests/ytd", GetPTOUsedYTDs)
               .WithName("GetPTOUsedYTDs")
               .Produces<IEnumerable<PTOHistory>>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapPost("/pto/requests", AddPTORequest)
               .WithName("AddPTORequest")
               .Produces<PTORequest>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapPut("/pto/requests/{id}", UpdatePTORequest)
               .WithName("UpdatePTORequest")
               .Produces<PTORequest>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapPost("/pto/requests/{id}/approve", ApprovePTORequest)
               .WithName("ApprovePTORequest")
               .Produces<PTORequest>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapPost("/pto/requests/{id}/deny", DenyPTORequest)
               .WithName("DenyPTORequest")
               .Produces<PTORequest>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapGet("/pto/holidays", GetHolidays)
               .WithName("GetHolidays")
               .Produces<IEnumerable<PTOHoliday>>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapPost("/pto/requests/AddAttendee", AddAttendeeToEvent)
               .WithName("AddAttendeeToEvent")
               .Produces<PTORequest>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);
        }

        public static async Task<IResult> GetPTORequestById(IRequestsService requestsService, int id, HttpContext httpContext)
        {
            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }

            PTORequest? request = await requestsService.GetRequestByIdAsync(id);
            if (request == null) { return Results.NotFound(); }

            bool authorized = await requestsService.CanUserAccessRequestAsync(request, username);
            if (!authorized) { return Results.Unauthorized(); }

            return Results.Ok(request);
        }

        public static async Task<IResult> GetAttachmentsById(IRequestsService requestsService, [FromRoute] int id, HttpContext httpContext)
        {
            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }

            PTORequest? request = await requestsService.GetRequestByIdAsync(id);
            if (request == null) { return Results.NotFound(); }

            bool authorized = await requestsService.CanUserAccessRequestAsync(request, username);
            if (!authorized) { return Results.Unauthorized(); }

            IEnumerable<FileAttachmentViewModel> attachments = await requestsService.GetAttachmentsByRequestIdAsync(id);
            return Results.Ok(attachments);
        }

        public static async Task<IResult> GetAllScheduledRequests(IRequestsService requestsService, IEmployeesService employeesService, HttpContext httpContext)
        {
            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }

            var user = await employeesService.GetEmployeeByIdOrUsernameAsync(username);
            if (user == null) { return Results.Unauthorized(); }

            var isAdmin = await employeesService.EmployeeIsAdminAsync(user.EmployeeNumber);
            if (!isAdmin) { return Results.Unauthorized(); }

            IEnumerable<PTORequest> requests = await requestsService.GetAllScheduledRequestsAsync();
            return Results.Ok(requests);
        }

        public static async Task<IResult> GetApprovedUpcomingEmployeesRequests(IRequestsService requestsService, [FromBody] string[] ids, HttpContext httpContext)
        {
            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }

            IEnumerable<PTORequest> requests = await requestsService.GetApprovedUpcomingEmployeesRequestsAsync(ids);
            if (requests.Any())
            {
                bool authorized = await requestsService.CanUserAccessRequestAsync(requests.First(), username);
                if (!authorized) { return Results.Unauthorized(); }
            }

            return Results.Ok(requests);
        }

        public static async Task<IResult> GetPendingUpcomingEmployeesRequests(IRequestsService requestsService, [FromBody] string[] ids, HttpContext httpContext)
        {
            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }

            IEnumerable<PTORequest> requests = await requestsService.GetPendingUpcomingEmployeesRequestsAsync(ids);
            if (requests.Any())
            {
                bool authorized = await requestsService.CanUserAccessRequestAsync(requests.First(), username);
                if (!authorized) { return Results.Unauthorized(); }
            }

            return Results.Ok(requests);
        }

        public static async Task<IResult> GetApprovedUpcomingEmployeeRequests(IRequestsService requestsService, string id, HttpContext httpContext)
        {
            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }

            IEnumerable<PTORequest> requests = await requestsService.GetApprovedUpcomingEmployeeRequestsAsync(id);
            if (requests.Any())
            {
                bool authorized = await requestsService.CanUserAccessRequestAsync(requests.First(), username);
                if (!authorized) { return Results.Unauthorized(); }
            }

            return Results.Ok(requests);
        }

        public static async Task<IResult> GetPendingUpcomingEmployeeRequests(IRequestsService requestsService, string id, HttpContext httpContext)
        {
            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }

            IEnumerable<PTORequest> requests = await requestsService.GetPendingUpcomingEmployeeRequestsAsync(id);
            if (requests.Any())
            {
                bool authorized = await requestsService.CanUserAccessRequestAsync(requests.First(), username);
                if (!authorized) { return Results.Unauthorized(); }
            }

            return Results.Ok(requests);
        }

        public static async Task<IResult> GetPTOUsedYTD(IRequestsService requestsService, HttpContext httpContext, string id)
        {
            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }

            IEnumerable<PTOHistory> histories = await requestsService.GetPTOUsedYTDAsync(id);
            if (histories.Any())
            {
                bool authorized = await requestsService.CanUserAccessRequestAsync(histories.First(), username);
                if (!authorized) { return Results.Unauthorized(); }
            }

            return Results.Ok(histories);
        }

        public static async Task<IResult> GetPTOUsedYTDs(IRequestsService requestsService, HttpContext httpContext, [FromBody] string[] ids)
        {
            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }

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
                                                        EmailService emailService,
                                                        HttpContext httpContext,
                                                        HttpRequest request)
        {
            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }

            var form = await request.ReadFormAsync();
            var formdata = form["request"].FirstOrDefault();
            if (string.IsNullOrEmpty(formdata)) { return Results.BadRequest("Request data not provided."); }
            var ptoRequest = JsonSerializer.Deserialize<PTORequest>(formdata, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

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
                Title = $"{ptoRequest.NameToString()} PTO: {ptoRequest.StartDate}",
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
                FileAttachmentViewModel attachment = await fileService.UploadAttachment(file);
                await requestsService.AddAttachmentToRequestAsync(ptoRequest.Id, attachment.Id);
            }

            await emailService.SendNewRequestNotification(username, ptoRequest, user, supervisor);
            return Results.Created($"/pto/requests", ptoRequest);
        }

        public static async Task<IResult> UpdatePTORequest(IFileService fileService,
                                                           ICalendarService calendarService,
                                                           IRequestsService requestsService,
                                                           IEmployeesService employeesService,
                                                           HttpRequest request,
                                                           HttpContext httpContext)
        {
            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }

            var form = await request.ReadFormAsync();
            var formdata = form["request"].FirstOrDefault();
            if (string.IsNullOrEmpty(formdata)) { return Results.BadRequest("Request data not provided."); }
            var newRequest = JsonSerializer.Deserialize<PTORequest>(formdata, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            PTORequest? oldRequest = await requestsService.GetRequestByIdAsync(newRequest!.Id);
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
                        FileAttachmentViewModel attachment = await fileService.UploadAttachment(file);
                        await requestsService.AddAttachmentToRequestAsync(newRequest.Id, attachment.Id);
                    }
                }
                else
                {
                    var files = request.Form.Files.ToArray();
                    foreach (var file in files)
                    {
                        FileAttachmentViewModel? exAttachment = existingAttachments.FirstOrDefault(x => x.FileName.ToUpper() == file.FileName.ToUpper());
                        if (exAttachment != null)
                        {
                            FileAttachmentViewModel? updatedAttachment = await fileService.UpdateAttachment(exAttachment!.Id, file);
                            await requestsService.AddAttachmentToRequestAsync(newRequest.Id, updatedAttachment!.Id);
                        }
                        else
                        {
                            FileAttachmentViewModel attachment = await fileService.UploadAttachment(file);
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
                    await fileService.DeleteAttachment(attachment.Id);
                }
            }

            return Results.Ok(newRequest);
        }

        public static async Task<IResult> ApprovePTORequest(IRequestsService requestsService,
                                                            ICalendarService calendarService,
                                                            IEmployeesService employeesService,
                                                            EmailService emailService,
                                                            [FromBody] PTORequest request,
                                                            HttpContext httpContext)
        {
            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }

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

            await emailService.SendApprovedRequestNotification(username, request, currentUser);
            return Results.Ok(request);
        }

        public static async Task<IResult> DenyPTORequest(IRequestsService requestsService,
                                                         ICalendarService calendarService,
                                                         IEmployeesService employeesService,
                                                         EmailService emailService,
                                                         [FromBody] PTORequest request,
                                                         HttpContext httpContext)
        {
            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }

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
                await emailService.SendDeletedRequestNotification(username, request, currentUser);
            }
            else
            {
                await emailService.SendDeniedRequestNotification(username, request, currentUser);
            }

            return Results.Ok();
        }

        public static async Task<IResult> GetHolidays(IRequestsService requestsService)
        {
            IEnumerable<PTOHoliday> holidays = await requestsService.GetHolidaysAsync();
            return Results.Ok(holidays);
        }

        public static async Task<IResult> AddAttendeeToEvent(IRequestsService requestsService,
                                                             IEmployeesService employeesService,
                                                             ICalendarService calendarService,
                                                             [FromBody] PTORequest request,
                                                             HttpContext httpContext)
        {
            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }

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
