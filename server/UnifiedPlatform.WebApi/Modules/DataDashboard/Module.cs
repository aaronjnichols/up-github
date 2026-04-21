using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Security;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard
{
    public class Module : BaseModule
    {
        public override string RootPath => "/data-dashboards";

        public override string ModuleCode => "ESGDashboard";

        public override string DisplayName => "ESG Dashboard";

        public override ModuleRoleType[] RoleTypes => [ModuleRoleType.User, ModuleRoleType.Admin];

        public override void Configure(WebApplication app)
        {
            CategoriesEndpoints.AddCategoriesEndpoints(app, RootPath);
            MetricsEndpoints.AddMetricsEndpoints(app, RootPath);
            DataPointsEndpoints.AddDataPointsEndpoints(app, RootPath);
            ValueTypesEndpoints.AddValueTypesEndpoints(app, RootPath);
            UnitsOfMeasureEndpoints.AddUnitsOfMeasureEndpoints(app, RootPath);
            CardTypesEndpoints.AddCardTypesEndpoints(app, RootPath);
            ChartTypesEndpoints.AddChartTypesEndpoints(app, RootPath);
            DashboardsEndpoints.AddDashboardsEndpoints(app, RootPath);
            SectionsEndpoints.AddSectionsEndpoints(app, RootPath);
            ChartsEndpoints.AddChartsEndpoints(app, RootPath);
            ChartMetricsEndpoints.AddChartMetricsEndpoints(app, RootPath);
            ChartDateRangeFiltersEndpoints.AddChartDateRangeFiltersEndpoints(app, RootPath);
            ChartAggregationsEndpoints.AddChartAggregationsEndpoints(app, RootPath);
            CardsEndpoints.AddCardsEndpoints(app, RootPath);
            CardDateRangeFiltersEndpoints.AddCardDateRangeFiltersEndpoints(app, RootPath);
            CardAggregationsEndpoints.AddCardAggregationsEndpoints(app, RootPath);
            DateOptionsEndpoints.AddDateOptionsEndpoints(app, RootPath);
            TablesEndpoints.AddTablesEndpoints(app, RootPath);
        }

        public override void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService, IModuleSecurityService moduleSecurityService)
        {
            base.Initialize(builder, configurationService, moduleSecurityService);

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(DataDashboardAuthorizationPolicies.DataDashboardUserVerification,
                    policy => policy.RequireRole(SecurityGroups[ModuleRoleType.User.Name].Concat(SecurityGroups[ModuleRoleType.Admin.Name])));
                options.AddPolicy(DataDashboardAuthorizationPolicies.DataDashboardAdminVerification,
                    policy => policy.RequireAssertion(context => DataDashboardSecurity.IsAdmin(context)));
            });

            builder.Services.AddScoped<Services.ICategoriesService, Services.CategoriesService>();
            builder.Services.AddScoped<Services.IMetricsService, Services.MetricsService>();
            builder.Services.AddScoped<Services.IDataPointsService, Services.DataPointsService>();
            builder.Services.AddScoped<Services.IValueTypesService, Services.ValueTypesService>();
            builder.Services.AddScoped<Services.IUnitsOfMeasureService, Services.UnitsOfMeasureService>();
            builder.Services.AddScoped<Services.ICardTypesService, Services.CardTypesService>();
            builder.Services.AddScoped<Services.IChartTypesService, Services.ChartTypesService>();
            builder.Services.AddScoped<Services.IDashboardsService, Services.DashboardsService>();
            builder.Services.AddScoped<Services.ISectionsService, Services.SectionsService>();
            builder.Services.AddScoped<Services.IChartsService, Services.ChartsService>();
            builder.Services.AddScoped<Services.IChartMetricsService, Services.ChartMetricsService>();
            builder.Services.AddScoped<Services.IChartDateRangeFiltersService, Services.ChartDateRangeFiltersService>();
            builder.Services.AddScoped<Services.IChartAggregationsService, Services.ChartAggregationsService>();
            builder.Services.AddScoped<Services.ICardsService, Services.CardsService>();
            builder.Services.AddScoped<Services.ICardDateRangeFiltersService, Services.CardDateRangeFiltersService>();
            builder.Services.AddScoped<Services.ICardAggregationsService, Services.CardAggregationsService>();
            builder.Services.AddScoped<Services.IDateOptionsService, Services.DateOptionsService>();
            builder.Services.AddScoped<Services.ITablesService, Services.TablesService>();
        }
    }
}
