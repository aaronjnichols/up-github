using System.Net.Http;
using System.Text.Json;
using Azure.Core;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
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

            app.MapGet("/pto/requests/{id}/download", DownloadPTORequest)
               .WithName("DownloadPTORequest")
               .Produces<PTORequest>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapGet("/pto/holidays", GetHolidays)
               .WithName("GetHolidays")
               .Produces<IEnumerable<PTOHoliday>>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized);
        }

        public static async Task<IResult> GetPTORequestById(IRequestsService requestsService, int id, HttpContext httpContext)
        {
            PTORequest request = await requestsService.GetRequestByIdAsync(id);

            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }
            bool authorized = await requestsService.CanUserAccessRequestAsync(request, username);
            if (!authorized) { return Results.Unauthorized(); }

            return Results.Ok(request);
        }

        public static async Task<IResult> GetAttachmentsById(IRequestsService requestsService, [FromRoute] int id, HttpContext httpContext)
        {
            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }
            PTORequest request = await requestsService.GetRequestByIdAsync(id);
            bool authorized = await requestsService.CanUserAccessRequestAsync(request, username);
            if (!authorized) { return Results.Unauthorized(); }

            IEnumerable<FileAttachmentViewModel> attachments = await requestsService.GetAttachmentsByRequestIdAsync(id);
            return Results.Ok(attachments);
        }

        public static async Task<IResult> GetAllScheduledRequests(IRequestsService requestsService, HttpContext httpContext)
        {
            IEnumerable<PTORequest> requests = await requestsService.GetAllScheduledRequestsAsync();

            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }
            if (requests != null)
            {
                bool authorized = await requestsService.CanUserAccessRequestAsync(requests.First(), username);
                if (!authorized) { return Results.Unauthorized(); }
            }

            return Results.Ok(requests);
        }

        public static async Task<IResult> GetApprovedUpcomingEmployeesRequests(IRequestsService requestsService, [FromBody] string[] ids, HttpContext httpContext)
        {
            IEnumerable<PTORequest> requests = await requestsService.GetApprovedUpcomingEmployeesRequestsAsync(ids);

            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }
            if (requests != null)
            {
                bool authorized = await requestsService.CanUserAccessRequestAsync(requests.First(), username);
                if (!authorized) { return Results.Unauthorized(); }
            }

            return Results.Ok(requests);
        }

        public static async Task<IResult> GetPendingUpcomingEmployeesRequests(IRequestsService requestsService, [FromBody] string[] ids, HttpContext httpContext)
        {
            IEnumerable<PTORequest> requests = await requestsService.GetPendingUpcomingEmployeesRequestsAsync(ids);

            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }
            if (requests != null)
            {
                bool authorized = await requestsService.CanUserAccessRequestAsync(requests.First(), username);
                if (!authorized) { return Results.Unauthorized(); }
            }

            return Results.Ok(requests);
        }

        public static async Task<IResult> GetApprovedUpcomingEmployeeRequests(IRequestsService requestsService, string id, HttpContext httpContext)
        {
            IEnumerable<PTORequest> requests = await requestsService.GetApprovedUpcomingEmployeeRequestsAsync(id);

            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }
            if (requests != null)
            {
                bool authorized = await requestsService.CanUserAccessRequestAsync(requests.First(), username);
                if (!authorized) { return Results.Unauthorized(); }
            }

            return Results.Ok(requests);
        }

        public static async Task<IResult> GetPendingUpcomingEmployeeRequests(IRequestsService requestsService, string id, HttpContext httpContext)
        {
            IEnumerable<PTORequest> requests = await requestsService.GetPendingUpcomingEmployeeRequestsAsync(id);

            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }
            if (requests != null)
            {
                bool authorized = await requestsService.CanUserAccessRequestAsync(requests.First(), username);
                if (!authorized) { return Results.Unauthorized(); }
            }

            return Results.Ok(requests);
        }

        public static async Task<IResult> GetPTOUsedYTD(IRequestsService requestsService, HttpContext httpContext, string id)
        {
            IEnumerable<PTOHistory> histories = await requestsService.GetPTOUsedYTDAsync(id);

            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }
            if (histories != null)
            {
                bool authorized = await requestsService.CanUserAccessRequestAsync(histories.First(), username);
                if (!authorized) { return Results.Unauthorized(); }
            }

            return Results.Ok(histories);
        }

        public static async Task<IResult> GetPTOUsedYTDs(IRequestsService requestsService, HttpContext httpContext, [FromBody] string[] ids)
        {
            IEnumerable<PTOHistory> histories = await requestsService.GetPTOUsedYTDsAsync(ids);

            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }
            if (histories != null)
            {
                bool authorized = await requestsService.CanUserAccessRequestAsync(histories.First(), username);
                if (!authorized) { return Results.Unauthorized(); }
            }

            return Results.Ok(histories);
        }

        public static async Task<IResult> AddPTORequest([FromServices] IFileService fileService, IRequestsService requestsService, HttpRequest request)
        {
            var form = await request.ReadFormAsync();
            var formdata = form["request"].FirstOrDefault();
            if (string.IsNullOrEmpty(formdata)) { return Results.BadRequest("Request data not provided."); }
            var ptoRequest = JsonSerializer.Deserialize<PTORequest>(formdata, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            ptoRequest!.StartDate = requestsService.RoundToNearestHalfHour(ptoRequest.StartDate);
            ptoRequest.EndDate = requestsService.RoundToNearestHalfHour(ptoRequest.EndDate);
            HashSet<DateTime> holidays = await requestsService.GetHolidaysAsDateTimeAsync();
            ptoRequest.TotalHours = requestsService.CalculateWorkHours(ptoRequest.StartDate, ptoRequest.EndDate, holidays);

            await requestsService.AddRequestAsync(ptoRequest);

            foreach (var file in form.Files)
            {
                FileAttachmentViewModel attachment = await fileService.UploadAttachment(file);
                await requestsService.AddAttachmentToRequestAsync(ptoRequest.Id, attachment.Id);
            }

            return Results.Created($"/pto/request/add", ptoRequest);
        }

        public static async Task<IResult> UpdatePTORequest([FromServices] IFileService fileService, IRequestsService requestsService, HttpRequest request, HttpContext httpContext)
        {
            var form = await request.ReadFormAsync();
            var formdata = form["request"].FirstOrDefault();
            if (string.IsNullOrEmpty(formdata)) { return Results.BadRequest("Request data not provided."); }
            var newRequest = JsonSerializer.Deserialize<PTORequest>(formdata, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            PTORequest oldRequest = await requestsService.GetRequestByIdAsync(newRequest!.Id);

            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }

            bool authorized = await requestsService.CanUserAccessRequestAsync(oldRequest, username);
            if (!authorized) { return Results.Unauthorized(); }

            newRequest.StartDate = requestsService.RoundToNearestHalfHour(newRequest.StartDate);
            newRequest.EndDate = requestsService.RoundToNearestHalfHour(newRequest.EndDate);
            HashSet<DateTime> holidays = await requestsService.GetHolidaysAsDateTimeAsync();
            newRequest.TotalHours = requestsService.CalculateWorkHours(newRequest.StartDate, newRequest.EndDate, holidays);

            IEnumerable<FileAttachmentViewModel> existingAttachments = await requestsService.GetAttachmentsByRequestIdAsync(newRequest.Id);
            await requestsService.UpdateRequestAsync(oldRequest, newRequest);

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

        public static async Task<IResult> ApprovePTORequest(IRequestsService requestsService, [FromBody] PTORequest request, HttpContext httpContext)
        {
            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }

            bool authorized = await requestsService.CanUserAccessRequestAsync(request, username);
            if (!authorized) { return Results.Unauthorized(); }

            await requestsService.ApproveRequestAsync(request, request.ApprovedBy, request.ApprovedNotes ?? "");
            return Results.Ok(request);
        }

        public static async Task<IResult> DenyPTORequest(IRequestsService requestsService, [FromBody] PTORequest request, HttpContext httpContext)
        {
            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }

            bool authorized = await requestsService.CanUserAccessRequestAsync(request, username);
            if (!authorized) { return Results.Unauthorized(); }

            await requestsService.DenyRequestAsync(request, request.DeletedBy, request.DeletedNotes ?? "");
            return Results.Ok();
        }

        public static async Task<IResult> DownloadPTORequest(IRequestsService requestsService, IEmployeesService employeesService, HttpContext httpContext, int id)
        {
            var username = httpContext.User.Identity?.Name?.Replace("AHI\\", "");
            if (username == null) { return Results.Unauthorized(); }

            PTORequest request = await requestsService.GetRequestByIdAsync(id);
            bool authorized = await requestsService.CanUserAccessRequestAsync(request, username);
            if (!authorized) { return Results.Unauthorized(); }

            PTOEmployee requestor = await employeesService.GetEmployeeByIdOrUsernameAsync(request.EmployeeNumber);
            byte[] icsContent = requestsService.GenerateICSFile(request, requestor.Email);
            return Results.File(icsContent, ContentType.ApplicationOctetStream.ToString(), $"PTO: {request.NameToString()} - {request.StartDate}");
        }

        public static async Task<IResult> GetHolidays(IRequestsService requestsService)
        {
            IEnumerable<PTOHoliday> holidays = await requestsService.GetHolidaysAsync();
            return Results.Ok(holidays);
        }
    }
}
