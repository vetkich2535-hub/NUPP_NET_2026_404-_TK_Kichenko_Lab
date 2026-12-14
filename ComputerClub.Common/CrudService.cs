using System.Text.Encodings.Web;
using System.Text.Json;

namespace ComputerClub.Common;

// Дженерік CRUD сервіс, дані зберігаються у колекції List
public class CrudService<T> : ICrudService<T> where T : class, IEntity
{
    private List<T> _items = new();

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public void Create(T element)
    {
        if (_items.Any(x => x.Id == element.Id))
            throw new InvalidOperationException("Такий елемент вже існує.");
        _items.Add(element);
    }

    public T Read(Guid id) => _items[IndexOf(id)];

    public IEnumerable<T> ReadAll() => _items.ToList();

    public void Update(T element) => _items[IndexOf(element.Id)] = element;

    public void Remove(T element) => _items.RemoveAt(IndexOf(element.Id));

    // Додаткове завдання: збереження у файл
    public void Save(string FilePath) =>
        File.WriteAllText(FilePath, JsonSerializer.Serialize(_items, Options));

    // Додаткове завдання: завантаження з файлу
    public void Load(string FilePath) =>
        _items = JsonSerializer.Deserialize<List<T>>(File.ReadAllText(FilePath), Options) ?? new();

    private int IndexOf(Guid id)
    {
        var index = _items.FindIndex(x => x.Id == id);
        return index >= 0 ? index : throw new KeyNotFoundException("Елемент не знайдено.");
    }
}
