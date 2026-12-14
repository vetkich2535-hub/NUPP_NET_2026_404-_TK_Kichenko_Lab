using ComputerClub.Infrastructure.Models;

namespace ComputerClub.Infrastructure.Repositories;

public interface IRepository<T> where T : class
{
    Task<T> GetByIdAsync(int id);
    Task<IEnumerable<T>> GetAllAsync();
    Task AddAsync(T entity);
    Task Update(T entity);
    Task Delete(T entity);
}

/// <summary>Розширення: пошук за Guid та пагінація, потрібні сервісу.</summary>
public interface IModelRepository<T> : IRepository<T> where T : BaseModel
{
    Task<T?> GetByPublicIdAsync(Guid publicId);
    Task<IEnumerable<T>> GetPageAsync(int page, int amount);
    Task<int> SaveChangesAsync();
}
