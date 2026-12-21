using System.Data;
using CSharpFunctionalExtensions;
using Shared.SharedKernel;

namespace DirectoryService;

public interface ITransactionManager
{
    Task<IDbTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);

    Task<Result<int, Error>> SaveChangesAsync(CancellationToken cancellationToken = default);
}
