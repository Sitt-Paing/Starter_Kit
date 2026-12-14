using Microsoft.EntityFrameworkCore.Query;
using Starter_Kit.Domain.Common;
using System.Linq.Expressions;

namespace Starter_Kit.Application.Interfaces.Repository.Base;

public interface IRepositoryBase<T> where T : class
{
    IQueryable<T> FindAll { get; }
    IQueryable<T> FindByConditions(Expression<Func<T, bool>> conditionExpression);
    IReadOnlyList<T> Get();
    Task<IReadOnlyList<T>> GetAsync();
    Task<IReadOnlyList<T>> GetAsync(Expression<Func<T, bool>> predicate);

    Task<IReadOnlyList<T>> GetAsync(
        Expression<Func<T, bool>>? predicate = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        string? includeString = null,
        bool disabledTracking = true);

    Task<IReadOnlyList<T>> GetAsync(
        Expression<Func<T, bool>>? predicate = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        List<Expression<Func<T, object>>>? includes = null,
        bool disabledTracking = true);

    Task<IReadOnlyList<T>> GetPaginationAsync(
        Func<IQueryable<T>, IOrderedQueryable<T>> orderBy,
        List<Expression<Func<T, object>>>? includes = null,
        int skip = 0, int take = 10,
        bool disabledTracking = true);

    Task<IReadOnlyList<T>> GetPaginationAsync(
        Expression<Func<T, bool>> predicate,
        Func<IQueryable<T>, IOrderedQueryable<T>> orderBy,
        List<Expression<Func<T, object>>>? includes = null,
        int skip = 0, int take = 10,
        bool disabledTracking = true);

    Task<PageResult<T>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        Expression<Func<T, bool>>? predicate = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        List<Expression<Func<T, object>>>? includes = null,
        bool disabledTracking = true);

    Task<T?> GetByIdAsync(object key);
    Task<T?> GetByIdAsync(params object[] keys);
    Task<T?> GetFirstAsync(Expression<Func<T, bool>> predicate);

    Task<T?> GetFirstAsync(
        Expression<Func<T, bool>>? predicate = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        bool disabledTracking = true);

    Task<T?> GetLastAsync(
        Func<IQueryable<T>, IOrderedQueryable<T>> orderBy,
        Expression<Func<T, bool>>? predicate = null,
        bool disabledTracking = true);

    Task<List<dynamic>> GetDynamicAsync(string query);
    Task<IReadOnlyList<T>> GetFromSqlAsync(FormattableString sql);
    Task<IReadOnlyList<T>> GetFromSqlInterpolatedAsync(FormattableString sql);
    Task<IReadOnlyList<T>> GetFromSqlRawAsync(string sql);
    void Attach(T entity);
    void Create(T entity);
    void CreateRange(IEnumerable<T> entities);
    void Update(T entity);
    void UpdateRange(IEnumerable<T> entities);

    Task<int> UpdateBulk(Expression<Func<T, bool>> predicate,
        Action<UpdateSettersBuilder<T>> setPropertyCalls);

    void Delete(T entity);
    void DeleteRange(IEnumerable<T> entities);
    Task<bool> AnyAsync(Expression<Func<T, bool>> conditionExpression);
    Task<int> CountAsync();
    Task<int> CountAsync(Expression<Func<T, bool>> conditionExpression);
}

