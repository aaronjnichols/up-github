using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Security;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard
{
    public static class DataPointsEndpoints
    {
        public static void AddDataPointsEndpoints(this WebApplication app, string rootPath = "/")
        {
            var dataPointsPath = UrlExtensions.CombineUrlPath(rootPath, "datapoints");

            app.MapGet(dataPointsPath, GetAllDataPointsAsync)
                .WithName("GetAllDataPoints")
                .WithSummary("Get all data points")
                .Produces<IEnumerable<DataPointViewModel>>(StatusCodes.Status200OK);

            app.MapGet(UrlExtensions.CombineUrlPath(dataPointsPath, "{id}"), GetDataPointByIdAsync)
                .WithName("GetDataPointById")
                .WithSummary("Get data point by ID")
                .Produces<DataPointViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);

            app.MapPost(dataPointsPath, CreateDataPointAsync)
                .WithName("CreateDataPoint")
                .WithSummary("Create a new data point")
                .Produces<DataPointViewModel>(StatusCodes.Status201Created)
                .Accepts<DataPointViewModel>("application/json")
                .RequireAdmin();

            app.MapPut(UrlExtensions.CombineUrlPath(dataPointsPath, "{id}"), UpdateDataPointAsync)
                .WithName("UpdateDataPoint")
                .WithSummary("Update an existing data point")
                .Produces<DataPointViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Accepts<DataPointViewModel>("application/json")
                .RequireAdmin();

            app.MapDelete(UrlExtensions.CombineUrlPath(dataPointsPath, "{id}"), DeleteDataPointAsync)
                .WithName("DeleteDataPoint")
                .WithSummary("Delete a data point")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAdmin();
        }

        private static async Task<IResult> GetAllDataPointsAsync(
            string? applicationCode,
            DateOnly? startDate,
            DateOnly? endDate,
            IDataPointsService dataPointsService)
        {
            var dataPoints = await dataPointsService.GetAllDataPoints(applicationCode, startDate, endDate);
            var viewModels = dataPoints.Select(ToViewModel);
            return Results.Ok(viewModels);
        }

        private static async Task<IResult> GetDataPointByIdAsync(
            int id,
            IDataPointsService dataPointsService)
        {
            var dataPoint = await dataPointsService.GetDataPointById(id);

            if (dataPoint == null)
                return Results.NotFound();

            return Results.Ok(ToViewModel(dataPoint));
        }

        private static async Task<IResult> CreateDataPointAsync(
            DataPointViewModel request,
            IDataPointsService dataPointsService)
        {
            var created = await dataPointsService.CreateDataPoint(request);
            var viewModel = ToViewModel(created);
            return Results.Created($"/data-dashboards/datapoints/{created.Id}", viewModel);
        }

        private static async Task<IResult> UpdateDataPointAsync(
            int id,
            DataPointViewModel request,
            IDataPointsService dataPointsService)
        {
            request.Id = id;
            var updated = await dataPointsService.UpdateDataPoint(request);

            if (updated == null)
                return Results.NotFound();

            return Results.Ok(ToViewModel(updated));
        }

        private static async Task<IResult> DeleteDataPointAsync(
            int id,
            IDataPointsService dataPointsService)
        {
            var deleted = await dataPointsService.SoftDeleteDataPoint(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        }

        private static DataPointViewModel ToViewModel(DataDashboardDataPoint dataPoint)
        {
            return new DataPointViewModel
            {
                Id = dataPoint.Id,
                MetricId = dataPoint.MetricId,
                ValueTypeId = dataPoint.ValueTypeId,
                NumericValue = dataPoint.NumericValue,
                TextValue = dataPoint.TextValue,
                EntryDateUtc = dataPoint.EntryDateUtc,
                CreatedUtc = dataPoint.CreatedUtc,
                CreatedBy = dataPoint.CreatedBy,
                ModifiedUtc = dataPoint.ModifiedUtc,
                ModifiedBy = dataPoint.ModifiedBy
            };
        }
    }
}

