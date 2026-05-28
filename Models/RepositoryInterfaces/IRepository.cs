using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AllesApp.Models.RepositoryInterfaces
{
    public interface IRepository<T> where T : class
    {
        Task<T> GetAsync(Guid id);
        Task<IEnumerable<T>> GetAllAsync();
        Task<T> AddAsync(T item);
        Task<T> UpdateAsync(T item);
        Task DeleteAsync(Guid id);
    }
}