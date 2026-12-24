using DirectoryService;
using FileService;
using Framework.Endpoints;
using Framework.Logging;
using Framework.Swagger;

namespace FileService.Configurations;

public static class DependencyInjectionExtensions
{
    public static IServiceCollection AddConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddSerilogLogging(configuration, "FileService")
            .AddOpenApiSpec("FileService", "v1")
            .AddEndpoints(typeof(DependencyInjectionCoreExtensions).Assembly)
            .AddInfrastructurePostgres(configuration)
            .AddS3(configuration)
            .AddVideoProcessing(configuration);

        services
            .AddCore(configuration);

        return services;
    }
}