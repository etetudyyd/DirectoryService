using Core.Abstractions;
using Core.Validation;
using CSharpFunctionalExtensions;
using DirectoryService.FilesStorage;
using DirectoryService.VOs;
using FluentValidation;
using Framework.Endpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;
using Shared.SharedKernel;

namespace DirectoryService.Features.Queries.GetDownloadUrl;

public class GenerateDownloadUrlEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/files/download/url/{*path}", async Task<EndpointResult<string>>(
            [FromRoute] string path,
            [FromServices] GetDownloadUrlHandler handler,
            CancellationToken cancellationToken) =>
        {
            var query = new GetDownloadUrlQuery(path);
            return await handler.Handle(query, cancellationToken);
        }).DisableAntiforgery();
    }
}

public class GetDownloadUrlHandler : IQueryHandler<string, GetDownloadUrlQuery>
{
    private readonly IFileStorageProvider _fileStorageProvider;
    private readonly IValidator<GetDownloadUrlQuery> _validator;
    private readonly ILogger<GetDownloadUrlHandler> _logger;

    public GetDownloadUrlHandler(
        IFileStorageProvider fileStorageProvider,
        ILogger<GetDownloadUrlHandler> logger,
        IValidator<GetDownloadUrlQuery> validator)
    {
        _fileStorageProvider = fileStorageProvider;
        _logger = logger;
        _validator = validator;
    }

    public async Task<Result<string, Errors>> Handle(GetDownloadUrlQuery query, CancellationToken cancellationToken)
    {
        var validatorResult = await _validator.ValidateAsync(query, cancellationToken);
        if (!validatorResult.IsValid)
        {
            _logger.LogInformation("Invalid request: {query}", query);
            return validatorResult.ToErrors();
        }

        string path = query.Path;

        (string bucket, string? prefix, string key) = StorageKeyParser.TryParse(path);

        var storageKey = StorageKey.Create(bucket, prefix, key).Value;

        var downloadResult = await _fileStorageProvider.GetDownloadUrlAsync(storageKey);

        if (downloadResult.IsFailure)
        {
            _logger.LogInformation("Failed generation to download file url with id:{key}", key);
            return downloadResult.Error.ToErrors();
        }

        _logger.LogInformation("Download file url was generated with id:{key}", key);

        return downloadResult.Value.PresignedUrl;
    }
}