using Microsoft.Extensions.DependencyInjection;
using UnifiedPlatform.TextExtraction.Core.Abstractions;
using UnifiedPlatform.TextExtraction.Core.Adapters;
using UnifiedPlatform.TextExtraction.Core.Services;

namespace UnifiedPlatform.TextExtraction.Core;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddTextExtractionCore(this IServiceCollection services)
    {
        services.AddSingleton<IExtractionModelAdapter, OpenAiCompatibleAdapter>();
        services.AddSingleton<IExtractionModelAdapter, AzureOpenAiSdkAdapter>();
        services.AddSingleton<IExtractionModelAdapter, GoogleGenAiAdapter>();
        services.AddSingleton<IAdapterRegistry, AdapterRegistry>();

        services.AddSingleton<IBboxOverlayRenderer, BboxOverlayRenderer>();
        services.AddSingleton<IRunsheetExporter, RunsheetExporter>();
        services.AddSingleton<IPdfTriageService, PdfTriageService>();
        services.AddSingleton<ITextExtractionPipeline, TextExtractionPipeline>();

        return services;
    }
}
