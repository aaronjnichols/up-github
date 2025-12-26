using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard
{
    public class Module : IModule
    {
        public string RootPath => "/data-dashboards";

        private string esgDashboardAdminGroup = string.Empty;

        public void AddClaims(IHttpContextAccessor httpContextAccessor, List<string> claims)
        {
            if (httpContextAccessor.HttpContext?.User.IsInRole(esgDashboardAdminGroup) == true)
            {
                claims.Add("ESG_DASHBOARD_ADMIN");
            }
        }

        public void Configure(WebApplication app)
        {
            CategoriesEndpoints.AddCategoriesEndpoints(app, RootPath);
            MetricsEndpoints.AddMetricsEndpoints(app, RootPath);
            DataPointsEndpoints.AddDataPointsEndpoints(app, RootPath);
            ValueTypesEndpoints.AddValueTypesEndpoints(app, RootPath);
            UnitsOfMeasureEndpoints.AddUnitsOfMeasureEndpoints(app, RootPath);
            CardTypesEndpoints.AddCardTypesEndpoints(app, RootPath);
            ChartTypesEndpoints.AddChartTypesEndpoints(app, RootPath);
            DashboardsEndpoints.AddDashboardsEndpoints(app, RootPath);
            ChartsEndpoints.AddChartsEndpoints(app, RootPath);
            ChartMetricsEndpoints.AddChartMetricsEndpoints(app, RootPath);
            ChartDateRangeFiltersEndpoints.AddChartDateRangeFiltersEndpoints(app, RootPath);
            ChartAggregationsEndpoints.AddChartAggregationsEndpoints(app, RootPath);
            CardsEndpoints.AddCardsEndpoints(app, RootPath);
            CardDateRangeFiltersEndpoints.AddCardDateRangeFiltersEndpoints(app, RootPath);
            CardAggregationsEndpoints.AddCardAggregationsEndpoints(app, RootPath);
        }

        public void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService)
        {
            esgDashboardAdminGroup = configurationService.ESGDashboardConfig.AdminGroup;

            builder.Services.AddScoped<Services.ICategoriesService, Services.CategoriesService>();
            builder.Services.AddScoped<Services.IMetricsService, Services.MetricsService>();
            builder.Services.AddScoped<Services.IDataPointsService, Services.DataPointsService>();
            builder.Services.AddScoped<Services.IValueTypesService, Services.ValueTypesService>();
            builder.Services.AddScoped<Services.IUnitsOfMeasureService, Services.UnitsOfMeasureService>();
            builder.Services.AddScoped<Services.ICardTypesService, Services.CardTypesService>();
            builder.Services.AddScoped<Services.IChartTypesService, Services.ChartTypesService>();
            builder.Services.AddScoped<Services.IDashboardsService, Services.DashboardsService>();
            builder.Services.AddScoped<Services.IChartsService, Services.ChartsService>();
            builder.Services.AddScoped<Services.IChartMetricsService, Services.ChartMetricsService>();
            builder.Services.AddScoped<Services.IChartDateRangeFiltersService, Services.ChartDateRangeFiltersService>();
            builder.Services.AddScoped<Services.IChartAggregationsService, Services.ChartAggregationsService>();
            builder.Services.AddScoped<Services.ICardsService, Services.CardsService>();
            builder.Services.AddScoped<Services.ICardDateRangeFiltersService, Services.CardDateRangeFiltersService>();
            builder.Services.AddScoped<Services.ICardAggregationsService, Services.CardAggregationsService>();
        }
    }
}
