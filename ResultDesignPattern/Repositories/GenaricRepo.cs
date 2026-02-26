using Microsoft.EntityFrameworkCore;
using ResultDesignPattern.Models;
using ResultDesignPattern.Repositories.IRepositories;
using ResultDesignPattern.utils;
using System.Linq.Expressions;

namespace ResultDesignPattern.Repositories
{
    public class GenaricRepo<T> : IGenaricRepo<T> where T : class
    {
        #region ctor
        private DBContext _db;
        public DbSet<T> DbSet;
        private ILogger<GenaricRepo<DbSet<T>>> _logger;
        public GenaricRepo(DBContext db,ILogger<GenaricRepo<DbSet<T>>> logger)
        {
            _logger = logger;
            _db = db;
            this.DbSet = db.Set<T>();
        }
        #endregion

        public async Task<IEnumerable<TResult>> GetAllAsync<TResult>(Expression<Func<T, bool>>? Filter = null, string IncludeProperty = null, int? Take = null, Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null, Expression<Func<T, TResult>>? select = null)
        {
            try
            {
                IQueryable<T> query = DbSet.AsNoTracking();
                if(Filter != null)
                {
                    query = query.Where(Filter);
                }
                if(IncludeProperty != null)
                {
                    foreach(var item in IncludeProperty.Split(new char[] {','}, StringSplitOptions.RemoveEmptyEntries))
                    {
                        query = query.Include(item);
                    }
                }
                if(orderBy != null)
                {
                    query = orderBy(query);
                }
                if(Take != null)
                {
                    query = query.Take(Take.Value);
                }
                if(select != null)
                {
                    return await query.Select(select).ToListAsync();
                }
                return await query.Cast<TResult>().ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Database query failed");
                return new List<TResult>();
            }
        }

        public async Task<Result<TResult>> GetByIdAsync<TResult>(
            Expression<Func<T, bool>> predicate,
            string? IncludeProperty = null, 
            Expression<Func<T, TResult>>? selector = null)
        {
            try
            {
                IQueryable<T> query = DbSet.AsQueryable();
                if (IncludeProperty != null)
                {
                    foreach (var item in IncludeProperty.Split(new char[] {','}, StringSplitOptions.RemoveEmptyEntries))
                    {
                        query = query.Include(item);
                    }
                }

                if (selector != null)
                {
                    var result = await query
                            .Where(predicate)
                            .Select(selector)
                            .FirstOrDefaultAsync();

                    if (result == null)
                        return Result<TResult>.Fail(
                            Error.NotFoundError("Entity not found."));

                    return Result<TResult>.Ok(result);
                }
                else
                {
                    var entity = await query.FirstOrDefaultAsync(predicate);

                    if (entity == null)
                        return Result<TResult>.Fail(
                            Error.NotFoundError("Entity not found."));

                    return Result<TResult>.Ok((TResult)(object)entity);
                }
            }
            catch(Exception ex)
            {
                _logger.LogError(ex, "error in GetByIdAsync genaric class");
                return Result<TResult>.Fail(Error.UnExpectedError("An error occurred."));
            }
        }

        public async Task<Result<T>> InsertAsync(T entity)
        {
            try
            {
                await DbSet.AddAsync(entity);
                return Result<T>.Ok(entity);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GenaricRepo InsertAsync");
                return Result<T>.Fail(Error.UnExpectedError("An error occurred while inserting."));
            }
        }

        
    }
}
