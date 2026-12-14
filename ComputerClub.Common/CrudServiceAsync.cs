using System.Collections.Concurrent;
using System.Text.Json;

namespace ComputerClub.Common;

/// <summary>
/// Thread-safe асинхронний CRUD-сервіс: ConcurrentDictionary у пам'яті,
/// JSON-файл (FilePath) на диску, пагінація та IEnumerable.
/// </summary>
public class CrudServiceAsync<T> : ICrudServiceAsync<T> where T : class, IEntity
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly ConcurrentDictionary<Guid, T> _items = new();
    private readonly SemaphoreSlim _fileLock = new(1, 1);   // один запис файлу за раз

    public string FilePath { get; }

    public CrudServiceAsync(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("FilePath is required", nameof(filePath));
        FilePath = filePath;
        LoadFromFile();
    }

    public Task<bool> CreateAsync(T element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return Task.FromResult(_items.TryAdd(element.Id, element));   // false - дублікат Id
    }

    public Task<T?> ReadAsync(Guid id) =>
        Task.FromResult(_items.TryGetValue(id, out var item) ? item : null);

    public Task<IEnumerable<T>> ReadAllAsync() =>
        Task.FromResult<IEnumerable<T>>(_items.Values.OrderBy(x => x.Id).ToList());

    /// <summary>Пагінація: page починається з 1, amount - розмір сторінки.</summary>
    public Task<IEnumerable<T>> ReadAllAsync(int page, int amount)
    {
        if (page < 1) throw new ArgumentOutOfRangeException(nameof(page), "Page must be >= 1");
        if (amount < 1) throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be >= 1");

        var result = _items.Values
            .OrderBy(x => x.Id)                 // стабільний порядок між викликами
            .Skip((page - 1) * amount)
            .Take(amount)
            .ToList();
        return Task.FromResult<IEnumerable<T>>(result);
    }

    public Task<bool> UpdateAsync(T element)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (!_items.TryGetValue(element.Id, out var current))
            return Task.FromResult(false);
        return Task.FromResult(_items.TryUpdate(element.Id, element, current));
    }

    public Task<bool> RemoveAsync(T element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return Task.FromResult(_items.TryRemove(element.Id, out _));
    }

    public async Task<bool> SaveAsync()
    {
        await _fileLock.WaitAsync();
        try
        {
            var snapshot = _items.Values.ToList();
            var dir = Path.GetDirectoryName(Path.GetFullPath(FilePath));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            var tmp = FilePath + ".tmp";        // пишемо у тимчасовий файл, потім підміняємо
            await using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write,
                             FileShare.None, 4096, useAsync: true))
            {
                await JsonSerializer.SerializeAsync(fs, snapshot, JsonOptions);
            }
            File.Move(tmp, FilePath, overwrite: true);
            return true;
        }
        catch (IOException) { return false; }
        finally { _fileLock.Release(); }
    }

    // Перебір по знімку: зміни з інших потоків не ламають foreach
    public IEnumerator<T> GetEnumerator() => _items.Values.ToList().GetEnumerator();
    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    private void LoadFromFile()
    {
        if (!File.Exists(FilePath)) return;
        try
        {
            var list = JsonSerializer.Deserialize<List<T>>(File.ReadAllText(FilePath));
            if (list == null) return;
            foreach (var item in list) _items.TryAdd(item.Id, item);
        }
        catch (JsonException) { /* пошкоджений файл - починаємо з порожньої колекції */ }
    }
}
