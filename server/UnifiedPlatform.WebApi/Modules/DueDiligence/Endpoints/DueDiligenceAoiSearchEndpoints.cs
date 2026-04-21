using System.Text.Json;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Security;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DueDiligence
{
    public static class DueDiligenceAoiSearchEndpoints
    {
        private const string CensusGeocoderUrl = "https://geocoding.geo.census.gov/geocoder/locations/onelineaddress";

        public static void AddDueDiligenceAoiSearchEndpoints(this WebApplication app, IModule module)
        {
            var path = UrlExtensions.CombineUrlPath(module.RootPath, "aoi-search");

            app.MapGet(path, SearchAsync)
                .WithName("SearchDueDiligenceAoi")
                .WithTags("Due Diligence")
                .Produces<IEnumerable<DueDiligenceAoiSearchResultViewModel>>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status502BadGateway)
                .RequireAuthorization(DueDiligenceAuthorizationPolicies.DueDiligenceUserVerification);
        }

        public static async Task<IResult> SearchAsync(string query, IHttpClientFactory httpClientFactory, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(query) || query.Trim().Length < 3)
            {
                return Results.Ok(Array.Empty<DueDiligenceAoiSearchResultViewModel>());
            }

            try
            {
                using var client = httpClientFactory.CreateClient();

                var url = $"{CensusGeocoderUrl}?address={Uri.EscapeDataString(query)}&benchmark=Public_AR_Current&format=json";
                var response = await client.GetAsync(url, cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    return Results.Problem(statusCode: StatusCodes.Status502BadGateway);
                }

                var payload = await response.Content.ReadAsStringAsync(cancellationToken);
                var censusResponse = JsonSerializer.Deserialize<CensusSearchResponse>(payload, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                var results = new List<DueDiligenceAoiSearchResultViewModel>();

                foreach (var match in censusResponse?.Result?.AddressMatches ?? [])
                {
                    var longitude = match.Coordinates?.X;
                    var latitude = match.Coordinates?.Y;

                    if (
                        longitude is null ||
                        latitude is null ||
                        !double.IsFinite(longitude.Value) ||
                        !double.IsFinite(latitude.Value))
                    {
                        continue;
                    }

                    results.Add(new DueDiligenceAoiSearchResultViewModel
                    {
                        Label = match.MatchedAddress ?? string.Empty,
                        Longitude = longitude.Value,
                        Latitude = latitude.Value
                    });

                    if (results.Count == 5)
                    {
                        break;
                    }
                }

                return Results.Ok(results);
            }
            catch
            {
                return Results.Problem(statusCode: StatusCodes.Status502BadGateway);
            }
        }

        private sealed class CensusSearchResponse
        {
            public CensusSearchResult? Result { get; set; }
        }

        private sealed class CensusSearchResult
        {
            public CensusAddressMatch[]? AddressMatches { get; set; }
        }

        private sealed class CensusAddressMatch
        {
            public string? MatchedAddress { get; set; }

            public CensusCoordinates? Coordinates { get; set; }
        }

        private sealed class CensusCoordinates
        {
            public double? X { get; set; }

            public double? Y { get; set; }
        }
    }
}
