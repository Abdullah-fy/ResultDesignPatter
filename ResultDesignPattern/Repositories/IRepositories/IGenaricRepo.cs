using ResultDesignPattern.utils;
using System.Linq.Expressions;

namespace ResultDesignPattern.Repositories.IRepositories
{
    public interface IGenaricRepo<T> where T : class
    {
        public Task<IEnumerable<TResult>> GetAllAsync<TResult>(Expression<Func<T, bool>>? Filter = null, string IncludeProperty = null, int? Take = null, Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null, Expression<Func<T, TResult>>? select = null);
        public Task<Result<TResult>> GetByIdAsync<TResult>(
           Expression<Func<T, bool>> predicate,
           string? IncludeProperty = null,
           Expression<Func<T, TResult>>? selector = null);
        public Task<Result<T>> InsertAsync(T entity);

        
    }
}
