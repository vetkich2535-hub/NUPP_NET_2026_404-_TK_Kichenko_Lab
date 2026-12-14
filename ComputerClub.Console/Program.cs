using System.Text;
using ComputerClub.Common;
using ComputerClub.Infrastructure;
using ComputerClub.Infrastructure.Mappers;
using ComputerClub.Infrastructure.Models;
using ComputerClub.Infrastructure.Repositories;
using ComputerClub.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

Console.OutputEncoding = Encoding.UTF8;

// Файл БД лежить у папці, з якої запущено застосунок (корінь репозиторію) - його додаємо в git
var options = new DbContextOptionsBuilder<ComputerClubContext>()
    .UseSqlite("Data Source=computerclub.db").Options;

// DbContext не потокобезпечний, тому паралельне створення з ЛР2 тут замінено послідовним
await using var context = new ComputerClubContext(options);
await context.Database.MigrateAsync();

var devices = new DbCrudServiceAsync<Device, DeviceModel>(new EfRepository<DeviceModel>(context), new DeviceMapper());
var clients = new DbCrudServiceAsync<Client, ClientModel>(new EfRepository<ClientModel>(context), new ClientMapper());
var sessions = new DbCrudServiceAsync<Session, SessionModel>(
    new EfRepository<SessionModel>(context, "Client", "Device"), new SessionMapper(context));

// ---------- 1. Create ----------
Console.WriteLine("=== 1. Create (запис у базу даних) ===");
if (!(await devices.ReadAllAsync()).Any())
{
    for (int i = 0; i < 10; i++) await devices.CreateAsync(Device.CreateNew());
    for (int i = 0; i < 8; i++) await clients.CreateAsync(Client.CreateNew());

    var clientIds = (await clients.ReadAllAsync()).Select(c => c.Id).ToArray();
    var deviceIds = (await devices.ReadAllAsync()).Select(d => d.Id).ToArray();
    for (int i = 0; i < 20; i++)
        await sessions.CreateAsync(Session.CreateNew(
            clientIds[Random.Shared.Next(clientIds.Length)],
            deviceIds[Random.Shared.Next(deviceIds.Length)]));

    // зв'язок багато-до-багатьох: турнір з трьома клієнтами
    var members = await context.Clients.OrderBy(c => c.Id).Take(3).ToListAsync();
    context.Tournaments.Add(new TournamentModel
    {
        Title = "CS2 Cup", Date = DateTime.UtcNow.AddDays(7), PrizePool = 5000, Clients = members
    });
    await context.SaveChangesAsync();
    Console.WriteLine("Базу заповнено початковими даними.");
}
else Console.WriteLine("Дані вже є в базі, початкове заповнення пропущено.");

var allDevices = (await devices.ReadAllAsync()).ToList();
var allClients = (await clients.ReadAllAsync()).ToList();
var allSessions = (await sessions.ReadAllAsync()).ToList();
Console.WriteLine($"У базі: пристроїв {allDevices.Count}, клієнтів {allClients.Count}, сеансів {allSessions.Count}");

// ---------- 2. ReadAll ----------
Console.WriteLine("\n=== 2. ReadAll (пристрої з БД) ===");
foreach (var d in allDevices) Console.WriteLine("  " + d.Describe());

// ---------- 3. Пагінація ----------
Console.WriteLine("\n=== 3. Пагінація пристроїв (сторінка 2, по 3) ===");
foreach (var d in await devices.ReadAllAsync(2, 3)) Console.WriteLine("  " + d.Describe());

// ---------- 4. Read / Update / Remove ----------
Console.WriteLine("\n=== 4. Read / Update / Remove ===");
var first = await devices.ReadAsync(allDevices[0].Id);
Console.WriteLine($"Read: {first.Describe()}");
first.PricePerHour += 10;
Console.WriteLine($"Update: {await devices.UpdateAsync(first)} -> {(await devices.ReadAsync(first.Id)).Describe()}");

var temp = new GamingPc("Temp-PC", 50, "Ryzen 5 7600", "RTX 4060", 16);   // пристрій без сеансів
Console.WriteLine($"Create: {await devices.CreateAsync(temp)}");
Console.WriteLine($"Remove: {await devices.RemoveAsync(temp)}");
try { await devices.ReadAsync(temp.Id); }
catch (KeyNotFoundException ex) { Console.WriteLine($"Читання видаленого: {ex.Message}"); }

// ---------- 5. Зв'язки ----------
Console.WriteLine("\n=== 5. Зв'язки (Include) ===");
var withRelations = await context.Clients.AsNoTracking()
    .Include(c => c.Profile)
    .Include(c => c.Sessions).ThenInclude(s => s.Device)
    .Include(c => c.Tournaments)
    .OrderBy(c => c.Id).ToListAsync();
foreach (var c in withRelations)
    Console.WriteLine($"{c.Nickname} ({c.Profile?.Email}): сеансів {c.Sessions.Count}, турнірів {c.Tournaments.Count}" +
                      (c.Sessions.Any() ? $", перший пристрій: {c.Sessions.First().Device.Name}" : ""));

// ---------- 6. LINQ-статистика за даними з БД ----------
void Stat(string name, IEnumerable<double> v) =>
    Console.WriteLine($"{name,-26} min = {v.Min(),9:F2}   max = {v.Max(),9:F2}   avg = {v.Average(),9:F2}");

Console.WriteLine("\n=== 6. Статистика (LINQ) ===");
Stat("Device.PricePerHour", allDevices.Select(d => d.PricePerHour));
Stat("Client.Balance", allClients.Select(c => c.Balance));
Stat("Session.Hours", allSessions.Select(s => (double)s.Hours));
Stat("Session сума (ціна*години)", allSessions.Select(s => s.PricePerHour * s.Hours));
Console.WriteLine($"ПК: {allDevices.OfType<GamingPc>().Count()}, приставок: {allDevices.OfType<GamingConsole>().Count()}");
