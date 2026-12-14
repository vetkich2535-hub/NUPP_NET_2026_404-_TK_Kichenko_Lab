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
