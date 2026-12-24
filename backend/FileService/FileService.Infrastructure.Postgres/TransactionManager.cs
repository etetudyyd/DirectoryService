using System.Data;
using CSharpFunctionalExtensions;
using DirectoryService.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Shared.SharedKernel;

namespace DirectoryService;

public class TransactionManager : ITransactionManager
{
    private readonly FileServiceDbContext _dbContext;
    private readonly ILogger<TransactionManager> _logger;

    public TransactionManager(
        FileServiceDbContext dbContext,
        ILogger<TransactionManager> logger)
    {
        _logger = logger;
        _dbContext = dbContext;
    }

    public async Task<IDbTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
            var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            return transaction.GetDbTransaction();
    }

    public async Task<Result<int, Error>> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.SaveChangesAsync(cancellationToken);

        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogError(ex, "Concurrency conflict during save");
            return Error.Failure("database", "Concurrency conflict during saving changes");
        }
        catch (OperationCanceledException ex)
        {
            _logger.LogError(ex, "Operation cancelled during save");
            return Error.Failure("database", "Operation cancelled during saving changes");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during save");
            return Error.Failure("database", "Unexpected error");
        }
    }
}