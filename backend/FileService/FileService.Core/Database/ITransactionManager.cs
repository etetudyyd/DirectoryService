using System.Data;
using CSharpFunctionalExtensions;
using Shared.SharedKernel;

namespace DirectoryService.Database;

public interface ITransactionManager
{
    Task<IDbTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);

    Task<Result<int, Error>> SaveChangesAsync(CancellationToken cancellationToken = default);
}
