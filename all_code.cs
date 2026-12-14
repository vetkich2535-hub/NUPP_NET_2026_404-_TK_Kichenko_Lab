// ===== ./all_code.cs =====

// ===== ./ComputerClub.Common/Client.cs =====
namespace ComputerClub.Common;

public class Client : IEntity
{
    private static readonly string[] Nicks = { "Shadow", "Viper", "Ghost", "Raven", "Blaze", "Frost", "Neo", "Hunter" };

    // Статичне поле: кількість створених клієнтів
    private static int _count;

    // Статичний конструктор
    static Client()
    {
        _count = 0;
    }

    public Guid Id { get; set; } = Guid.NewGuid();
    public string Nickname { get; set; } = "";
    public string Phone { get; set; } = "";
    public double Balance { get; set; }

    // Конструктор без параметрів
    // ЛР2: Interlocked замість _count++, бо клієнтів тепер створюють паралельно
    public Client() => Interlocked.Increment(ref _count);

    // Конструктор з параметрами
    public Client(string nickname, string phone, double balance) : this()
    {
        Nickname = nickname;
        Phone = phone;
        Balance = balance;
    }

    // Статичний метод
    public static int GetCount() => _count;

    // ЛР2: новий клієнт зі згенерованими даними
    public static Client CreateNew()
    {
        var rnd = Random.Shared;
        return new Client(
            nickname: $"{Nicks[rnd.Next(Nicks.Length)]}{rnd.Next(10, 999)}",
            phone: $"+38050{rnd.Next(1_000_000, 9_999_999)}",
            balance: Math.Round(rnd.NextDouble() * 1000, 2));
    }
}

// ===== ./ComputerClub.Common/ClientExtensions.cs =====
namespace ComputerClub.Common;

public static class ClientExtensions
{
    // Метод розширення: чи вистачає грошей на сеанс
    public static bool CanAfford(this Client client, Device device, int hours) =>
        client.Balance >= device.PricePerHour * hours;
}

// ===== ./ComputerClub.Common/CrudService.cs =====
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

// ===== ./ComputerClub.Common/CrudServiceAsync.cs =====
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

// ===== ./ComputerClub.Common/Device.cs =====
using System.Text.Json.Serialization;

namespace ComputerClub.Common;

// Абстрактний клас: ігровий пристрій клубу
[JsonDerivedType(typeof(GamingPc), "pc")]
[JsonDerivedType(typeof(GamingConsole), "console")]
public abstract class Device : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public double PricePerHour { get; set; }
    public bool IsAvailable { get; set; } = true;

    // Конструктор без параметрів
    protected Device() { }

    // Конструктор з параметрами
    protected Device(string name, double pricePerHour)
    {
        Name = name;
        PricePerHour = pricePerHour;
    }

    // Метод
    public virtual string Describe() =>
        $"{Name}, {PricePerHour} грн/год, {(IsAvailable ? "доступно" : "зайнято")}";

    // ЛР2: випадковий пристрій (ПК або приставка)
    public static Device CreateNew() =>
        Random.Shared.Next(2) == 0 ? GamingPc.CreateNew() : GamingConsole.CreateNew();
}

// ===== ./ComputerClub.Common/GamingConsole.cs =====
namespace ComputerClub.Common;

// Наслідування від Device
public class GamingConsole : Device
{
    private static readonly string[] ConsoleModels = { "PlayStation 5", "Xbox Series X", "Nintendo Switch", "PlayStation 4 Pro" };

    public string Model { get; set; } = "";
    public int GamepadCount { get; set; }
    public bool HasVr { get; set; }

    // Конструктор без параметрів
    public GamingConsole() { }

    // Конструктор з викликом базового
    public GamingConsole(string name, double price, string model, int gamepadCount, bool hasVr)
        : base(name, price)
    {
        Model = model;
        GamepadCount = gamepadCount;
        HasVr = hasVr;
    }

    // Перевизначений метод
    public override string Describe() =>
        $"Приставка {base.Describe()} ({Model}, геймпадів: {GamepadCount}, VR: {(HasVr ? "є" : "немає")})";

    // ЛР2: нова приставка зі згенерованими даними
    public static new GamingConsole CreateNew()
    {
        var rnd = Random.Shared;
        var console = new GamingConsole(
            name: $"Lounge-{rnd.Next(1, 10_000)}",
            price: rnd.Next(80, 181),
            model: ConsoleModels[rnd.Next(ConsoleModels.Length)],
            gamepadCount: rnd.Next(1, 5),
            hasVr: rnd.Next(2) == 0);
        console.IsAvailable = rnd.Next(2) == 0;
        return console;
    }
}

// ===== ./ComputerClub.Common/GamingPc.cs =====
namespace ComputerClub.Common;

// Наслідування від Device
public class GamingPc : Device
{
    private static readonly string[] Cpus = { "Ryzen 5 7600", "Ryzen 7 7800X3D", "Core i5-13400", "Core i7-14700", "Core i9-14900K" };
    private static readonly string[] Gpus = { "RTX 4060", "RTX 4070", "RTX 4080", "RX 7800 XT", "RTX 4090" };
    private static readonly int[] RamOptions = { 16, 32, 64 };

    public string Processor { get; set; } = "";
    public string VideoCard { get; set; } = "";
    public int RamGb { get; set; }

    // Конструктор без параметрів
    public GamingPc() { }

    // Конструктор з викликом базового
    public GamingPc(string name, double price, string processor, string videoCard, int ramGb)
        : base(name, price)
    {
        Processor = processor;
        VideoCard = videoCard;
        RamGb = ramGb;
    }

    // Перевизначений метод
    public override string Describe() =>
        $"ПК {base.Describe()} ({Processor}, {VideoCard}, {RamGb} ГБ)";

    // ЛР2: новий ПК зі згенерованими даними (Random.Shared - thread safe)
    public static new GamingPc CreateNew()
    {
        var rnd = Random.Shared;
        var pc = new GamingPc(
            name: $"PC-{rnd.Next(1, 10_000)}",
            price: rnd.Next(60, 201),
            processor: Cpus[rnd.Next(Cpus.Length)],
            videoCard: Gpus[rnd.Next(Gpus.Length)],
            ramGb: RamOptions[rnd.Next(RamOptions.Length)]);
        pc.IsAvailable = rnd.Next(2) == 0;
        return pc;
    }
}

// ===== ./ComputerClub.Common/ICrudService.cs =====
namespace ComputerClub.Common;

public interface ICrudService<T>
{
    public void Create(T element);
    public T Read(Guid id);
    public IEnumerable<T> ReadAll();
    public void Update(T element);
    public void Remove(T element);
}

// ===== ./ComputerClub.Common/ICrudServiceAsync.cs =====
namespace ComputerClub.Common;

// Асинхронний дженерік CRUD-інтерфейс (ЛР 2)
public interface ICrudServiceAsync<T> : IEnumerable<T>
{
    Task<bool> CreateAsync(T element);
    Task<T?> ReadAsync(Guid id);
    Task<IEnumerable<T>> ReadAllAsync();
    Task<IEnumerable<T>> ReadAllAsync(int page, int amount);
    Task<bool> UpdateAsync(T element);
    Task<bool> RemoveAsync(T element);
    Task<bool> SaveAsync();
}

// ===== ./ComputerClub.Common/IEntity.cs =====
namespace ComputerClub.Common;

// Інтерфейс: кожна сутність має ідентифікатор
public interface IEntity
{
    Guid Id { get; set; }
}

// ===== ./ComputerClub.Common/Session.cs =====
namespace ComputerClub.Common;

// Делегат: обробник завершення сеансу
public delegate void SessionFinishedHandler(Session session, double total);

public class Session : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClientId { get; set; }
    public Guid DeviceId { get; set; }
    public double PricePerHour { get; set; }
    public int Hours { get; set; }
    public bool IsFinished { get; set; }

    // Подія: сеанс завершено
    public event SessionFinishedHandler? Finished;

    // Конструктор без параметрів
    public Session() { }

    // Конструктор з параметрами
    public Session(Client client, Device device, int hours)
    {
        ClientId = client.Id;
        DeviceId = device.Id;
        PricePerHour = device.PricePerHour;
        Hours = hours;
    }

    // Метод, що викликає подію
    public void Finish()
    {
        if (IsFinished) return;
        IsFinished = true;
        Finished?.Invoke(this, PricePerHour * Hours);
    }

    // ЛР2: сеанс із випадковими пов'язаними Id
    public static Session CreateNew() => CreateNew(Guid.NewGuid(), Guid.NewGuid());

    // ЛР2: сеанс для конкретного клієнта та пристрою
    public static Session CreateNew(Guid clientId, Guid deviceId)
    {
        var rnd = Random.Shared;
        return new Session
        {
            ClientId = clientId,
            DeviceId = deviceId,
            PricePerHour = rnd.Next(60, 201),
            Hours = rnd.Next(1, 13),
            IsFinished = rnd.Next(2) == 0
        };
    }
}

// ===== ./ComputerClub.Console/Program.cs =====
using System.Diagnostics;
using System.Text;
using ComputerClub.Common;
using ComputerClub.Sync;

Console.OutputEncoding = Encoding.UTF8;

const int DeviceCount = 1200;
const int ClientCount = 1000;
const int SessionCount = 1500;

var dataDir = Path.Combine(AppContext.BaseDirectory, "data");
var devices = new CrudServiceAsync<Device>(Path.Combine(dataDir, "devices.json"));
var clients = new CrudServiceAsync<Client>(Path.Combine(dataDir, "clients.json"));
var sessions = new CrudServiceAsync<Session>(Path.Combine(dataDir, "sessions.json"));

// ---------- 1. Паралельне створення ----------
Console.WriteLine("=== 1. Паралельне створення об'єктів (Parallel.ForEachAsync) ===");
var sw = Stopwatch.StartNew();

await Parallel.ForEachAsync(Enumerable.Range(0, DeviceCount), async (_, _) =>
    await devices.CreateAsync(Device.CreateNew()));

await Parallel.ForEachAsync(Enumerable.Range(0, ClientCount), async (_, _) =>
    await clients.CreateAsync(Client.CreateNew()));

// сеанси посилаються на реальних клієнтів і пристрої
var clientIds = clients.Select(c => c.Id).ToArray();
var deviceIds = devices.Select(d => d.Id).ToArray();
await Parallel.ForEachAsync(Enumerable.Range(0, SessionCount), async (_, _) =>
    await sessions.CreateAsync(Session.CreateNew(
        clientIds[Random.Shared.Next(clientIds.Length)],
        deviceIds[Random.Shared.Next(deviceIds.Length)])));

sw.Stop();
Console.WriteLine($"Пристроїв: {devices.Count()}, клієнтів: {clients.Count()}, сеансів: {sessions.Count()}");
Console.WriteLine($"Час: {sw.ElapsedMilliseconds} мс; Client.GetCount() = {Client.GetCount()}");

// ---------- 2. Статистика LINQ ----------
void Stat(string name, IEnumerable<double> v) =>
    Console.WriteLine($"{name,-26} min = {v.Min(),9:F2}   max = {v.Max(),9:F2}   avg = {v.Average(),9:F2}");

Console.WriteLine("\n=== 2. Статистика (LINQ Min / Max / Average) ===");
var pcs = devices.OfType<GamingPc>().ToList();
var consoles = devices.OfType<GamingConsole>().ToList();
Console.WriteLine($"ПК: {pcs.Count}, приставок: {consoles.Count}");

Stat("Device.PricePerHour", devices.Select(d => d.PricePerHour));
Stat("GamingPc.RamGb", pcs.Select(p => (double)p.RamGb));
Stat("GamingConsole.GamepadCount", consoles.Select(c => (double)c.GamepadCount));
Stat("Client.Balance", clients.Select(c => c.Balance));
Stat("Session.Hours", sessions.Select(s => (double)s.Hours));
Stat("Session.PricePerHour", sessions.Select(s => s.PricePerHour));
Stat("Session сума (ціна*години)", sessions.Select(s => s.PricePerHour * s.Hours));

// ---------- 3. Пагінація ----------
Console.WriteLine("\n=== 3. Пагінація пристроїв (сторінка 2, по 5) ===");
foreach (var d in await devices.ReadAllAsync(2, 5))
    Console.WriteLine("  " + d.Describe());

// ---------- 4. Read / Update / Remove ----------
Console.WriteLine("\n=== 4. Read / Update / Remove ===");
var first = (await devices.ReadAllAsync()).First();
first.PricePerHour += 10;
Console.WriteLine($"Update: {await devices.UpdateAsync(first)} -> {first.Describe()}");
var last = (await devices.ReadAllAsync()).Last();
Console.WriteLine($"Remove: {await devices.RemoveAsync(last)}, знайдено після видалення: {await devices.ReadAsync(last.Id) != null}");

// ---------- 5. Збереження (5 паралельних SaveAsync) ----------
Console.WriteLine("\n=== 5. Збереження у файли ===");
var results = await Task.WhenAll(
    Enumerable.Range(0, 5).Select(_ => devices.SaveAsync())
        .Append(clients.SaveAsync())
        .Append(sessions.SaveAsync()));
Console.WriteLine($"Результати SaveAsync: {string.Join(", ", results)}");
Console.WriteLine($"Файли: {dataDir}");

// Перевірка поліморфної десеріалізації: новий сервіс читає той самий файл
var reloaded = new CrudServiceAsync<Device>(devices.FilePath);
Console.WriteLine($"Після Load: ПК = {reloaded.OfType<GamingPc>().Count()}, приставок = {reloaded.OfType<GamingConsole>().Count()}");

// ---------- 6. Примітиви синхронізації ----------
await SyncPrimitivesDemo.RunAllAsync();

// ===== ./ComputerClub.Console/Sync/SyncPrimitivesDemo.cs =====
using Out = System.Console;   // псевдонім: у рішенні є простір імен ComputerClub.Console

namespace ComputerClub.Sync;

/// <summary>Приклади примітивів синхронізації (у контексті комп'ютерного клубу).</summary>
public static class SyncPrimitivesDemo
{
    public static async Task RunAllAsync()
    {
        Out.WriteLine("\n=== 6. Примітиви синхронізації ===");
        LockDemo();
        InterlockedDemo();
        await SemaphoreSlimDemoAsync();
        AutoResetEventDemo();
        ReaderWriterLockDemo();
    }

    // lock: 100 000 паралельних поповнень каси клубу
    private static void LockDemo()
    {
        int unsafeCash = 0, safeCash = 0;
        var gate = new object();

        Parallel.For(0, 100_000, _ =>
        {
            unsafeCash++;                       // гонка: частина оновлень губиться
            lock (gate) { safeCash++; }         // безпечно
        });

        Out.WriteLine($"[lock] каса без lock: {unsafeCash}, з lock: {safeCash} (очікується 100000)");
    }

    // Interlocked: атомарний лічильник відвідувачів без блокування
    private static void InterlockedDemo()
    {
        int visitors = 0;
        Parallel.For(0, 100_000, _ => Interlocked.Increment(ref visitors));
        Out.WriteLine($"[Interlocked] відвідувачів: {visitors}");
    }

    // SemaphoreSlim: у клубі лише 3 вільні місця - решта клієнтів чекає
    private static async Task SemaphoreSlimDemoAsync()
    {
        using var seats = new SemaphoreSlim(3);
        int inside = 0, maxInside = 0;

        var clients = Enumerable.Range(1, 10).Select(async _ =>
        {
            await seats.WaitAsync();
            try
            {
                int now = Interlocked.Increment(ref inside);
                int seen;
                while (now > (seen = Volatile.Read(ref maxInside)))
                    Interlocked.CompareExchange(ref maxInside, now, seen);

                await Task.Delay(100);
                Interlocked.Decrement(ref inside);
            }
            finally { seats.Release(); }
        });
        await Task.WhenAll(clients);

        Out.WriteLine($"[SemaphoreSlim] 10 клієнтів, максимум одночасно за ПК: {maxInside} (місць 3)");
    }

    // AutoResetEvent: адміністратор сигналізує, що ПК звільнився
    private static void AutoResetEventDemo()
    {
        using var pcFree = new AutoResetEvent(false);
        string info = "";

        var waiting = new Thread(() =>
        {
            pcFree.WaitOne();
            Out.WriteLine($"[AutoResetEvent] клієнт дочекався: \"{info}\"");
        });
        waiting.Start();

        Thread.Sleep(200);
        info = "ПК Alpha-1 звільнився";
        pcFree.Set();
        waiting.Join();
    }

    // ReaderWriterLockSlim: багато читачів списку сеансів АБО один письменник
    private static void ReaderWriterLockDemo()
    {
        var rw = new ReaderWriterLockSlim();
        var log = new List<int>();

        Parallel.For(0, 1000, i =>
        {
            if (i % 10 == 0)
            {
                rw.EnterWriteLock();
                try { log.Add(i); } finally { rw.ExitWriteLock(); }
            }
            else
            {
                rw.EnterReadLock();
                try { _ = log.Count; } finally { rw.ExitReadLock(); }
            }
        });

        Out.WriteLine($"[ReaderWriterLockSlim] записів у журналі: {log.Count} (очікується 100)");
    }
}

