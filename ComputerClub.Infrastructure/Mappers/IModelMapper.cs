namespace ComputerClub.Infrastructure.Mappers;

/// <summary>Перетворення між доменним класом (ЛР1) і моделлю БД.</summary>
public interface IModelMapper<TDomain, TModel>
{
    Task<TModel> ToModelAsync(TDomain domain);          // новий запис для INSERT
    Task ApplyAsync(TDomain domain, TModel model);      // оновлення наявного запису
    TDomain ToDomain(TModel model);
}
