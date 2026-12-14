namespace Starter_Kit.Application.Interfaces.Repository.Base;

public interface IUnitOfWork : IDisposable, IAsyncDisposable
{
    IRepositoryBase<T> Repository<T>() where T : class;
    Task<int> SaveAsync(CancellationToken cancellationToken = default);
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
}
