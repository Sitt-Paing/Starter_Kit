
using Starter_Kit.Application.Interfaces.Repository.Base;
using Starter_Kit.Infrastructure.Persistence.Context;
using System.Data;
using System.Data.Common;
using System.Dynamic;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore;

namespace Starter_Kit.Infrastructure.Persistence.Repositories.Base;

public abstract class RepositoryBase<T>(ApplicationDbContext context) : IRepositoryBase<T> where T : class
{
    protected ApplicationDbContext Context { get; set; } = context;

    public IReadOnlyList<T> Get()
        => [.. Context.Set<T>().AsNoTracking()];

    public async Task<IReadOnlyList<T>?> GetAsync()
        => await Context.Set<T>().AsNoTracking().ToListAsync();

    public async Task<IReadOnlyList<T>?> GetAsync(Expression<Func<T, bool>> predicate)
        => await Context.Set<T>().Where(predicate).AsNoTracking().ToListAsync();

    public async Task<IReadOnlyList<T>?> GetAsync(Expression<Func<T, bool>>? predicate = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        string? includeString = null,
        bool disabledTrachking = true)
    {
        IQueryable<T> query = Context.Set<T>();

        if (disabledTrachking)
        {
            query = query.AsNoTracking();
        }

        if (!string.IsNullOrWhiteSpace(includeString))
        {
            query = query.Include(includeString);
        }

        if (predicate != null)
        {
            query = query.Where(predicate);
        }

        return orderBy != null ? await orderBy(query).ToListAsync() : (IReadOnlyList<T>)await query.ToListAsync();
    }

    public async Task<IReadOnlyList<T>?> GetAsync(Expression<Func<T, bool>>? predicate = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        List<Expression<Func<T, object>>>? includes = null,
        bool disabledTrachking = true)
    {
        IQueryable<T> query = Context.Set<T>();

        if (disabledTrachking)
        {
            query = query.AsNoTracking();
        }

        if (includes != null)
        {
            query = includes.Aggregate(query, (current, include) => current.Include(include));
        }

        if (predicate != null)
        {
            query = query.Where(predicate);
        }

        return orderBy != null ? await orderBy(query).ToListAsync() : (IReadOnlyList<T>)await query.ToListAsync();
    }

    public async Task<IReadOnlyList<T>?> GetPaginationAsync(
        Func<IQueryable<T>, IOrderedQueryable<T>> orderBy,
        List<Expression<Func<T, object>>>? includes = null,
        int skip = 0, int take = 10,
        bool disabledTrachking = true)
    {
        IQueryable<T> query = Context.Set<T>();

        if (disabledTrachking)
        {
            query = query.AsNoTracking();
        }

        if (includes != null)
        {
            query = includes.Aggregate(query, (current, include) => current.Include(include));
        }

        return await orderBy(query).Skip(skip).Take(take).ToListAsync();
    }

    public async Task<IReadOnlyList<T>?> GetPaginationAsync(
        Expression<Func<T, bool>> predicate,
        Func<IQueryable<T>, IOrderedQueryable<T>> orderBy,
        List<Expression<Func<T, object>>>? includes = null,
        int skip = 0, int take = 10,
        bool disabledTrachking = true)
    {
        IQueryable<T> query = Context.Set<T>();

        if (disabledTrachking)
        {
            query = query.AsNoTracking();
        }

        if (includes != null)
        {
            query = includes.Aggregate(query, (current, include) => current.Include(include));
        }

        if (predicate != null)
        {
            query = query.Where(predicate);
        }

        return await orderBy(query).Skip(skip).Take(take).ToListAsync();
    }

    public virtual async Task<T?> GetByIdAsync(object key)
        => await Context.Set<T>().FindAsync(key);

    public virtual async Task<T?> GetByIdAsync(params object[] keys)
        => await Context.Set<T>().FindAsync(keys);

    public virtual async Task<T?> GetFirstAsync(Expression<Func<T, bool>> predicate)
        => await Context.Set<T>().AsNoTracking().FirstOrDefaultAsync(predicate);

    public async Task<T?> GetFirstAsync(Expression<Func<T, bool>>? predicate = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        bool disabledTrachking = true)
    {
        IQueryable<T> query = Context.Set<T>();

        if (disabledTrachking)
        {
            query = query.AsNoTracking();
        }

        if (predicate != null)
        {
            query = query.Where(predicate);
        }

        return orderBy != null ? await orderBy(query).FirstOrDefaultAsync() : await query.FirstOrDefaultAsync();
    }

    public async Task<T?> GetLastAsync(Expression<Func<T, bool>>? predicate = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        bool disabledTrachking = true)
    {
        IQueryable<T> query = Context.Set<T>();

        if (disabledTrachking)
        {
            query = query.AsNoTracking();
        }

        if (predicate != null)
        {
            query = query.Where(predicate);
        }

        return orderBy != null ? await orderBy(query).LastOrDefaultAsync() : await query.LastOrDefaultAsync();
    }

    public async Task<List<dynamic>?> GetDynamicAsync(string query)
    {
        try
        {
            List<dynamic> list = [];

            await Context.Database.OpenConnectionAsync();

            DbCommand cmd = Context.Database.GetDbConnection().CreateCommand();
            cmd.CommandText = query;
            cmd.CommandType = CommandType.Text;
            DbDataReader dr = await cmd.ExecuteReaderAsync();
            DataTable dt = new();
            dt.Load(dr);

            await Context.Database.CloseConnectionAsync();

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
        catch (Exception ex)
        {
            return null;
        }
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
                {
                    int? @int = i;
                    return @int.GetValueOrDefault().ToString("###,##0");
                }
            case double d:
                {
                    double? @double = d;
                    return @double.GetValueOrDefault().ToString("###,##0");
                }
            default:
                return data.ToString() ?? "";
        }
    }

    public async Task<IReadOnlyList<T>?> GetFromSqlAsync(FormattableString sql)
        => await Context.Set<T>().FromSql(sql).AsNoTracking().ToListAsync();

    public async Task<IReadOnlyList<T>?> GetFromSqlInterpolatedAsync(FormattableString sql)
        => await Context.Set<T>().FromSql(sql).AsNoTracking().ToListAsync();

    public async Task<IReadOnlyList<T>?> GetFromSqlRawAsync(string sql)
        => await Context.Set<T>().FromSqlRaw(sql).AsNoTracking().ToListAsync();

    public void Attach(T entity)
        => Context.Set<T>().Attach(entity);

    public void Create(T entity)
        => _ = Context.Set<T>().Add(entity);

    public void CreateRange(List<T> entities)
        => Context.Set<T>().AddRange(entities);

    public void Update(T entity)
        => Context.Entry(entity).State = EntityState.Modified;

    public void UpdateRange(List<T> entities)
        => entities.ForEach(x => Context.Entry(x).State = EntityState.Modified);

    public async Task<int> UpdateBulk(Expression<Func<T, bool>> predicate,
        Action<UpdateSettersBuilder<T>> setPropertyCalls)
        => await Context.Set<T>().Where(predicate).ExecuteUpdateAsync(setPropertyCalls);

    public void Delete(T entity)
        => _ = Context.Set<T>().Remove(entity);

    public IQueryable<T> FindAll
        => Context.Set<T>().AsNoTracking();

    public IQueryable<T> FindByConditions(Expression<Func<T, bool>> conditionExpression)
        => Context.Set<T>().Where(conditionExpression).AsNoTracking();

    public async Task<bool> AnyAsync(Expression<Func<T, bool>> conditionExpression)
        => await Context.Set<T>().AsNoTracking().AnyAsync(conditionExpression);

    public async Task<int> CountAsync() => await Context.Set<T>().AsNoTracking().CountAsync();

    public async Task<int> CountAsync(Expression<Func<T, bool>> conditionExpression)
        => await Context.Set<T>().CountAsync(conditionExpression);
}