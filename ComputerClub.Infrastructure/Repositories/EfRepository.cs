using ComputerClub.Infrastructure.Models;
using Microsoft.EntityFrameworkCore;

namespace ComputerClub.Infrastructure.Repositories;

public class EfRepository<T> : IModelRepository<T> where T : BaseModel
{
    private readonly ComputerClubContext _context;
    private readonly DbSet<T> _set;
    private readonly string[] _includes;

    /// <param name="includes">Навігаційні властивості, які треба завжди підвантажувати (наприклад "Client", "Device").</param>
    public EfRepository(ComputerClubContext context, params string[] includes)
    {
        _context = context;
        _set = context.Set<T>();
        _includes = includes;
    }

    private IQueryable<T> Query()
    {
        IQueryable<T> q = _set;
        foreach (var include in _includes) q = q.Include(include);
        return q;
    }

    public async Task<T> GetByIdAsync(int id)
        => await Query().FirstOrDefaultAsync(x => x.Id == id)
           ?? throw new KeyNotFoundException($"{typeof(T).Name} {id} не знайдено.");

    public async Task<T?> GetByPublicIdAsync(Guid publicId)
        => await Query().FirstOrDefaultAsync(x => x.PublicId == publicId);

    public async Task<IEnumerable<T>> GetAllAsync()
        => await Query().AsNoTracking().OrderBy(x => x.Id).ToListAsync();

    public async Task<IEnumerable<T>> GetPageAsync(int page, int amount)
        => await Query().AsNoTracking().OrderBy(x => x.Id)
                        .Skip((page - 1) * amount).Take(amount).ToListAsync();

    public async Task AddAsync(T entity) => await _set.AddAsync(entity);

    public Task Update(T entity)
    {
        _set.Update(entity);
        return Task.CompletedTask;
    }

    public Task Delete(T entity)
    {
        _set.Remove(entity);
        return Task.CompletedTask;
    }

    public Task<int> SaveChangesAsync() => _context.SaveChangesAsync();
}
