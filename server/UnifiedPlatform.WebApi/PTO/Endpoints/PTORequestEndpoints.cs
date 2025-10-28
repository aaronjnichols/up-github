using Azure.Core;
using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.WebApi.PTO.Services;
using UnifiedPlatform.WebApi.PTO.ViewModels;

namespace UnifiedPlatform.WebApi.PTO.Endpoints
{
    public static class PTORequestEndpoints
    {
        public static void AddPTORequestEndpoints(this WebApplication app)
        {
            app.MapGet("/pto/request/{id}", GetPTORequestById)
                .WithName("GetPTORequestById")
                .Produces<PTORequest>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapGet("/pto/request/all", GetAllScheduledRequests)
                .WithName("GetAllScheduledRequests")
                .Produces<IEnumerable<PTORequest>>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapGet("/pto/request/latest/{id}", GetLastRequestByEmployee)
                .WithName("GetLastRequestByEmployee")
                .Produces<PTORequest>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapGet("/pto/request/approved/{id}", GetApprovedUpcomingEmployeeRequests)
                .WithName("GetApprovedUpcomingEmployeeRequests")
                .Produces<IEnumerable<PTORequest>>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapGet("/pto/request/pending/{id}", GetPendingUpcomingEmployeeRequests)
                .WithName("GetPendingUpcomingEmployeeRequests")
                .Produces<IEnumerable<PTORequest>>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapPost("/pto/request/approved", GetApprovedUpcomingEmployeesRequests)
                .WithName("GetApprovedUpcomingEmployeesRequests")
                .Produces<IEnumerable<PTORequest>>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapPost("/pto/request/pending", GetPendingUpcomingEmployeesRequests)
                .WithName("GetPendingUpcomingEmployeesRequests")
                .Produces<IEnumerable<PTORequest>>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapGet("/pto/request/ytd/{id}", GetPTOUsedYTD)
                .WithName("GetPTOUsedYTD")
                .Produces<IEnumerable<PTOHistory>>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapPost("/pto/request/ytd", GetPTOUsedYTDs)
                .WithName("GetPTOUsedYTDs")
                .Produces<IEnumerable<PTOHistory>>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapPost("/pto/request/add", AddPTORequest)
                .WithName("AddPTORequest")
                .Produces<PTORequest>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapPost("/pto/request/update/{id}", UpdatePTORequest)
                .WithName("UpdatePTORequest")
                .Produces<PTORequest>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapPost("/pto/request/approve/{id}", ApprovePTORequest)
                .WithName("ApprovePTORequest")
                .Produces<PTORequest>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapPost("/pto/request/deny/{id}", DenyPTORequest)
                .WithName("DenyPTORequest")
                .Produces<PTORequest>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapPost("/pto/request/delete/{id}", DeletePTORequest)
                .WithName("DeletePTORequest")
                .Produces<PTORequest>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapGet("/pto/request/download/{id}", DownloadPTORequest)
                .WithName("DownloadPTORequest")
                .Produces<PTORequest>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);
        }

        public static async Task<IResult> GetPTORequestById(IRequestsService requestsService, int id)
        {
            PTORequest requests = await requestsService.GetRequestByIdAsync(id);
            return Results.Ok(requests);
        }

        public static async Task<IResult> GetAllScheduledRequests(IRequestsService requestsService)
        {
            IEnumerable<PTORequest> requests = await requestsService.GetAllScheduledRequestsAsync();
            return Results.Ok(requests);
        }

        public static async Task<IResult> GetLastRequestByEmployee(IRequestsService requestsService, string id)
        {
            PTORequest requests = await requestsService.GetLastRequestByEmployeeAsync(id);
            return Results.Ok(requests);
        }

        public static async Task<IResult> GetApprovedUpcomingEmployeesRequests(IRequestsService requestsService, [FromBody] string[] ids)
        {
            IEnumerable<PTORequest> requests = await requestsService.GetApprovedUpcomingEmployeesRequestsAsync(ids);
            return Results.Ok(requests);
        }

        public static async Task<IResult> GetPendingUpcomingEmployeesRequests(IRequestsService requestsService, [FromBody] string[] ids)
        {
            IEnumerable<PTORequest> requests = await requestsService.GetPendingUpcomingEmployeesRequestsAsync(ids);
            return Results.Ok(requests);
        }

        public static async Task<IResult> GetApprovedUpcomingEmployeeRequests(IRequestsService requestsService, string id)
        {
            IEnumerable<PTORequest> requests = await requestsService.GetApprovedUpcomingEmployeeRequestsAsync(id);
            return Results.Ok(requests);
        }

        public static async Task<IResult> GetPendingUpcomingEmployeeRequests(IRequestsService requestsService, string id)
        {
            IEnumerable<PTORequest> requests = await requestsService.GetPendingUpcomingEmployeeRequestsAsync(id);
            return Results.Ok(requests);
        }

        public static async Task<IResult> GetPTOUsedYTD(IRequestsService requestsService, string id)
        {
            IEnumerable<PTOHistory> requests = await requestsService.GetPTOUsedYTDAsync(id);
            return Results.Ok(requests);
        }

        public static async Task<IResult> GetPTOUsedYTDs(IRequestsService requestsService, [FromBody] string[] ids)
        {
            IEnumerable<PTOHistory> requests = await requestsService.GetPTOUsedYTDsAsync(ids);
            return Results.Ok(requests);
        }

        public static async Task<IResult> AddPTORequest(IRequestsService requestsService, PTORequest request)
        {
            request.StartDate = requestsService.RoundToNearestHalfHour(request.StartDate);
            request.EndDate = requestsService.RoundToNearestHalfHour(request.EndDate);
            HashSet<DateTime> holidays = await requestsService.GetHolidaysAsDateTimeAsync();
            request.TotalHours = requestsService.CalculateWorkHours(request.StartDate, request.EndDate, holidays);

            // TODO: file service

            await requestsService.AddRequestAsync(request);
            PTORequest newRequest = await requestsService.GetLastRequestByEmployeeAsync(request.EmployeeNumber);
            return Results.Created($"/pto/request/add", newRequest);
        }

        public static async Task<IResult> UpdatePTORequest(IRequestsService requestsService, [FromBody] PTORequest newRequest)
        {
            PTORequest oldRequest = await requestsService.GetRequestByIdAsync(newRequest.Id);

            newRequest.StartDate = requestsService.RoundToNearestHalfHour(newRequest.StartDate);
            newRequest.EndDate = requestsService.RoundToNearestHalfHour(newRequest.EndDate);
            HashSet<DateTime> holidays = await requestsService.GetHolidaysAsDateTimeAsync();
            newRequest.TotalHours = requestsService.CalculateWorkHours(newRequest.StartDate, newRequest.EndDate, holidays);

            // TODO: file service

            await requestsService.UpdateRequestAsync(oldRequest, newRequest);
            return Results.Ok(newRequest);
        }

        public static async Task<IResult> ApprovePTORequest(IRequestsService requestsService, [FromBody] PTORequest request)
        {
            await requestsService.ApproveRequestAsync(request, request.ApprovedBy, request.ApprovedNotes ?? "");
            PTORequest approvedRequest = await requestsService.GetLastRequestByEmployeeAsync(request.EmployeeNumber);
            return Results.Ok(approvedRequest);
        }

        public static async Task<IResult> DenyPTORequest(IRequestsService requestsService, [FromBody] PTORequest request)
        {
            await requestsService.DenyRequestAsync(request, request.DeletedNotes ?? "");
            return Results.Ok();
        }

        public static async Task<IResult> DeletePTORequest(IRequestsService requestsService, int id)
        {
            await requestsService.DeleteRequestAsync(id);
            return Results.NoContent();
        }

        public static async Task<IResult> DownloadPTORequest(IRequestsService requestsService, IEmployeesService employeesService, int id)
        {
            PTORequest request = await requestsService.GetRequestByIdAsync(id);
            PTOEmployee requestor = await employeesService.GetEmployeeByIdOrUsernameAsync(request.EmployeeNumber);
            byte[] icsContent = requestsService.GenerateICSFile(request, requestor.Email);
            return Results.File(icsContent, ContentType.ApplicationOctetStream.ToString(), $"PTO: {request.NameToString()} - {request.StartDate}");
        }
    }
}
