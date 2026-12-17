using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using Starter_Kit.Application.Interfaces.Repository;
using Starter_Kit.Domain.Common;
using Starter_Kit.Infrastructure.Persistence.Context;
using System.Data;
using System.Data.Common;
using System.Dynamic;
using System.Linq.Expressions;

namespace Starter_Kit.Infrastructure.Persistence.Repositories;

public class RepositoryBase<T>(StarterKitDbContext context) : IRepositoryBase<T> where T : class
{
    protected StarterKitDbContext Context { get; } = context;

    public IReadOnlyList<T> Get()
        => [.. Context.Set<T>().AsNoTracking()];

    public async Task<IReadOnlyList<T>> GetAsync()
        => await Context.Set<T>().AsNoTracking().ToListAsync();

    public async Task<IReadOnlyList<T>> GetAsync(Expression<Func<T, bool>> predicate)
        => await Context.Set<T>().Where(predicate).AsNoTracking().ToListAsync();

    public async Task<IReadOnlyList<T>> GetAsync(
        Expression<Func<T, bool>>? predicate = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        string? includeString = null,
        bool disabledTracking = true)
    {
        IQueryable<T> query = BuildQuery(predicate, includeString: includeString, disabledTracking: disabledTracking);
        return orderBy != null ? await orderBy(query).ToListAsync() : await query.ToListAsync();
    }

    public async Task<IReadOnlyList<T>> GetAsync(
        Expression<Func<T, bool>>? predicate = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        List<Expression<Func<T, object>>>? includes = null,
        bool disabledTracking = true)
    {
        IQueryable<T> query = BuildQuery(predicate, includes: includes, disabledTracking: disabledTracking);
        return orderBy != null ? await orderBy(query).ToListAsync() : await query.ToListAsync();
    }

    public async Task<IReadOnlyList<T>> GetPaginationAsync(
        Func<IQueryable<T>, IOrderedQueryable<T>> orderBy,
        List<Expression<Func<T, object>>>? includes = null,
        int skip = 0, int take = 20,
        bool disabledTracking = true)
    {
        IQueryable<T> query = BuildQuery(includes: includes, disabledTracking: disabledTracking);
        return await orderBy(query).Skip(skip).Take(take).ToListAsync();
    }

    public async Task<IReadOnlyList<T>> GetPaginationAsync(
        Expression<Func<T, bool>> predicate,
        Func<IQueryable<T>, IOrderedQueryable<T>> orderBy,
        List<Expression<Func<T, object>>>? includes = null,
        int skip = 0, int take = 20,
        bool disabledTracking = true)
    {
        IQueryable<T> query = BuildQuery(predicate, includes: includes, disabledTracking: disabledTracking);
        return await orderBy(query).Skip(skip).Take(take).ToListAsync();
    }

    public async Task<PageResult<T>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        Expression<Func<T, bool>>? predicate = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        List<Expression<Func<T, object>>>? includes = null,
        bool disabledTracking = true)
    {
        pageNumber = pageNumber < 1 ? 1 : pageNumber;
        pageSize = pageSize < 1 ? 20 : pageSize;

        IQueryable<T> query = BuildQuery(predicate, includes: includes, disabledTracking: disabledTracking);

        int totalRecords = await query.CountAsync();
        if (orderBy != null)
        {
            query = orderBy(query);
        }

        List<T> items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PageResult<T>
        {
            Items = items,
            TotalRecords = totalRecords,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public virtual async Task<T?> GetByIdAsync(object key)
        => await Context.Set<T>().FindAsync(key);

    public virtual async Task<T?> GetByIdAsync(params object[] keys)
        => await Context.Set<T>().FindAsync(keys);

    public virtual async Task<T?> GetFirstAsync(Expression<Func<T, bool>> predicate)
        => await Context.Set<T>().AsNoTracking().FirstOrDefaultAsync(predicate);

    public async Task<T?> GetFirstAsync(
        Expression<Func<T, bool>>? predicate = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        bool disabledTracking = true)
    {
        IQueryable<T> query = BuildQuery(predicate, disabledTracking: disabledTracking);
        return orderBy != null ? await orderBy(query).FirstOrDefaultAsync() : await query.FirstOrDefaultAsync();
    }

    public async Task<T?> GetLastAsync(
        Func<IQueryable<T>, IOrderedQueryable<T>> orderBy,
        Expression<Func<T, bool>>? predicate = null,
        bool disabledTracking = true)
    {
        IQueryable<T> query = BuildQuery(predicate, disabledTracking: disabledTracking);
        return await orderBy(query).LastOrDefaultAsync();
    }

    public async Task<List<dynamic>> GetDynamicAsync(string query)
    {
        List<dynamic> list = [];
        DbConnection conn = Context.Database.GetDbConnection();
        bool wasOpen = conn.State == ConnectionState.Open;
        if (!wasOpen)
        {
            await Context.Database.OpenConnectionAsync();
        }

        try
        {
            await using DbCommand cmd = conn.CreateCommand();
            cmd.CommandText = query;
            cmd.CommandType = CommandType.Text;

            await using DbDataReader dr = await cmd.ExecuteReaderAsync();
            DataTable dt = new();
            dt.Load(dr);

            foreach (DataRow row in dt.Rows)
            {
                IDictionary<string, object?> item = new ExpandoObject();
                foreach (DataColumn col in dt.Columns)
                {
                    item.Add(col.ColumnName, ConvertSpecificDataType(row[col]));
                }

                list.Add(item);
            }

            return list;
        }
        finally
        {
            if (!wasOpen)
            {
                await Context.Database.CloseConnectionAsync();
            }
        }
    }

    public async Task<IReadOnlyList<T>> GetFromSqlAsync(FormattableString sql)
        => await Context.Set<T>().FromSql(sql).AsNoTracking().ToListAsync();

    public async Task<IReadOnlyList<T>> GetFromSqlInterpolatedAsync(FormattableString sql)
        => await Context.Set<T>().FromSql(sql).AsNoTracking().ToListAsync();

    public async Task<IReadOnlyList<T>> GetFromSqlRawAsync(string sql)
        => await Context.Set<T>().FromSqlRaw(sql).AsNoTracking().ToListAsync();

    public void Attach(T entity)
        => Context.Set<T>().Attach(entity);

    public void Create(T entity)
        => _ = Context.Set<T>().Add(entity);

    public void CreateRange(IEnumerable<T> entities)
        => Context.Set<T>().AddRange(entities);

    public void Update(T entity)
        => Context.Entry(entity).State = EntityState.Modified;

    public void UpdateRange(IEnumerable<T> entities)
    {
        foreach (T entity in entities)
        {
            Context.Entry(entity).State = EntityState.Modified;
        }
    }

    public async Task<int> UpdateBulk(
        Expression<Func<T, bool>> predicate,
        Action<UpdateSettersBuilder<T>> setPropertyCalls)
        => await Context.Set<T>().Where(predicate).ExecuteUpdateAsync(setPropertyCalls);

    public void Delete(T entity)
        => _ = Context.Set<T>().Remove(entity);

    public void DeleteRange(IEnumerable<T> entities)
        => Context.Set<T>().RemoveRange(entities);

    public IQueryable<T> FindAll
        => Context.Set<T>().AsNoTracking();

    public IQueryable<T> FindByConditions(Expression<Func<T, bool>> conditionExpression)
        => Context.Set<T>().Where(conditionExpression).AsNoTracking();

    public async Task<bool> AnyAsync(Expression<Func<T, bool>> conditionExpression)
        => await Context.Set<T>().AsNoTracking().AnyAsync(conditionExpression);

    public async Task<int> CountAsync()
        => await Context.Set<T>().AsNoTracking().CountAsync();

    public async Task<int> CountAsync(Expression<Func<T, bool>> conditionExpression)
        => await Context.Set<T>().AsNoTracking().CountAsync(conditionExpression);

    private IQueryable<T> BuildQuery(
        Expression<Func<T, bool>>? predicate = null,
        string? includeString = null,
        List<Expression<Func<T, object>>>? includes = null,
        bool disabledTracking = true)
    {
        IQueryable<T> query = Context.Set<T>();

        if (disabledTracking)
        {
            query = query.AsNoTracking();
        }

        if (!string.IsNullOrWhiteSpace(includeString))
        {
            query = query.Include(includeString);
        }

        if (includes != null)
        {
            query = includes.Aggregate(query, (current, include) => current.Include(include));
        }

        if (predicate != null)
        {
            query = query.Where(predicate);
        }

        return query;
    }

    private static string ConvertSpecificDataType(object data)
    {
        switch (data)
        {
            case DBNull:
                return "";
            case DateTime dt:
                return dt.ToString("dd/MMM/yyyy");
            case int i:
                return i.ToString("###,##0");
            case double d:
                return d.ToString("###,##0");
            default:
                return data.ToString() ?? "";
        }
    }
}
