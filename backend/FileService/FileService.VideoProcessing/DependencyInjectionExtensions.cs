using DirectoryService.FfmpegProcess;
using DirectoryService.Pipeline;
using DirectoryService.Pipeline.Steps;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DirectoryService;

public static class DependencyInjectionExtensions
{
        public static IServiceCollection AddVideoProcessing(this IServiceCollection services, IConfiguration configuration)
        {
           services.Configure<VideoProcessingOptions>(
               configuration.GetSection(VideoProcessingOptions.SECTION_NAME));

           services.AddScoped<IProcessRunner, ProcessRunner>();
           services.AddScoped<IFfmpegProcessRunner, FfmpegProcessRunner>();
           
           services.AddScoped<IVideoProcessingService, VideoProcessingService>();
           services.AddScoped<IProcessingPipeline, ProcessingPipeline>();
           
           services.AddScoped<IProcessingStepHandler, InitializeStepHandler>();
           services.AddScoped<IProcessingStepHandler, ExtractMetadataStepHandler>();
           services.AddScoped<IProcessingStepHandler, GenerateHlsStepHandler>();
           services.AddScoped<IProcessingStepHandler, UploadHlsStepHandler>();
           services.AddScoped<IProcessingStepHandler, GeneratePreviewStepHandler>();
           services.AddScoped<IProcessingStepHandler, CleanupStepHandler>();
            
            return services;
        }
}
