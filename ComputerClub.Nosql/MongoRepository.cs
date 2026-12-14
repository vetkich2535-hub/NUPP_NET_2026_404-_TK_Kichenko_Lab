using ComputerClub.Infrastructure.Models;
using ComputerClub.Infrastructure.Repositories;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace ComputerClub.Nosql;

/// <summary>Репозиторій IRepository&lt;T&gt; поверх MongoDB (без Entity Framework).</summary>
public class MongoRepository<T> : IRepository<T> where T : BaseModel
{
    private readonly IMongoCollection<T> _collection;

    static MongoRepository()
    {
        // навігаційні властивості не зберігаємо (уникаємо циклів), зберігаємо лише плоскі дані
        TryMap<SessionModel>(cm => { cm.UnmapMember(x => x.Client); cm.UnmapMember(x => x.Device); });
        TryMap<ClientModel>(cm => { cm.UnmapMember(x => x.Profile); cm.UnmapMember(x => x.Sessions); cm.UnmapMember(x => x.Tournaments); });
        TryMap<ClientProfileModel>(cm => cm.UnmapMember(x => x.Client));
        TryMap<TournamentModel>(cm => cm.UnmapMember(x => x.Clients));
        TryMap<GamingPcModel>(cm => cm.UnmapMember(x => x.Sessions));
        TryMap<GamingConsoleModel>(cm => cm.UnmapMember(x => x.Sessions));
    }

    private static void TryMap<TModel>(Action<BsonClassMap<TModel>> configure)
    {
        if (BsonClassMap.IsClassMapRegistered(typeof(TModel))) return;
        BsonClassMap.RegisterClassMap<TModel>(cm => { cm.AutoMap(); configure(cm); });
    }

    public MongoRepository(IMongoDatabase db) => _collection = db.GetCollection<T>(typeof(T).Name);

    public async Task<T> GetByIdAsync(int id)
        => await _collection.Find(x => x.Id == id).FirstOrDefaultAsync()
           ?? throw new KeyNotFoundException($"{typeof(T).Name} {id} не знайдено.");

    public async Task<IEnumerable<T>> GetAllAsync()
        => await _collection.Find(_ => true).SortBy(x => x.Id).ToListAsync();

    public async Task AddAsync(T entity)
    {
        // у Mongo немає IDENTITY, тому int Id видаємо самі: максимум + 1
        var last = await _collection.Find(_ => true).SortByDescending(x => x.Id).FirstOrDefaultAsync();
        entity.Id = (last?.Id ?? 0) + 1;
        await _collection.InsertOneAsync(entity);
    }

    public async Task Update(T entity) => await _collection.ReplaceOneAsync(x => x.Id == entity.Id, entity);
    public async Task Delete(T entity) => await _collection.DeleteOneAsync(x => x.Id == entity.Id);
}
