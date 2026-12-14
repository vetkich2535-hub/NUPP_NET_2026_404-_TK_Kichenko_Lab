using ComputerClub.Common;
using ComputerClub.Infrastructure.Mappers;
using ComputerClub.Infrastructure.Models;
using ComputerClub.Infrastructure.Repositories;

namespace ComputerClub.Infrastructure.Services;

/// <summary>
/// Дженерік CRUD сервіс ЛР3: працює з доменними класами (Device, Client, Session),
/// а дані бере з бази через репозиторій.
/// </summary>
public class DbCrudServiceAsync<TDomain, TModel> : ICrudServiceAsync<TDomain>
    where TDomain : class, IEntity
    where TModel : BaseModel
{
    private readonly IModelRepository<TModel> _repository;
    private readonly IModelMapper<TDomain, TModel> _mapper;

    public DbCrudServiceAsync(IModelRepository<TModel> repository, IModelMapper<TDomain, TModel> mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<bool> CreateAsync(TDomain element)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (await _repository.GetByPublicIdAsync(element.Id) != null) return false;   // дублікат
        await _repository.AddAsync(await _mapper.ToModelAsync(element));
        return await SaveAsync();
    }

    public async Task<TDomain> ReadAsync(Guid id)
    {
        var model = await _repository.GetByPublicIdAsync(id)
                    ?? throw new KeyNotFoundException("Елемент не знайдено.");
        return _mapper.ToDomain(model);
    }

    public async Task<IEnumerable<TDomain>> ReadAllAsync()
        => (await _repository.GetAllAsync()).Select(_mapper.ToDomain).ToList();

    public async Task<IEnumerable<TDomain>> ReadAllAsync(int page, int amount)
    {
        if (page < 1) throw new ArgumentOutOfRangeException(nameof(page));
        if (amount < 1) throw new ArgumentOutOfRangeException(nameof(amount));
        return (await _repository.GetPageAsync(page, amount)).Select(_mapper.ToDomain).ToList();
    }

    public async Task<bool> UpdateAsync(TDomain element)
    {
        ArgumentNullException.ThrowIfNull(element);
        var model = await _repository.GetByPublicIdAsync(element.Id);
        if (model == null) return false;
        await _mapper.ApplyAsync(element, model);
        await _repository.Update(model);
        return await SaveAsync();
    }

    public async Task<bool> RemoveAsync(TDomain element)
    {
        ArgumentNullException.ThrowIfNull(element);
        var model = await _repository.GetByPublicIdAsync(element.Id);
        if (model == null) return false;
        await _repository.Delete(model);
        return await SaveAsync();
    }

    public async Task<bool> SaveAsync()
    {
        await _repository.SaveChangesAsync();
        return true;
    }
}
