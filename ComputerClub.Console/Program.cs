using System.Text;
using ComputerClub.Common;

Console.OutputEncoding = Encoding.UTF8;

var devices = new CrudService<Device>();
var pc = new GamingPc("Alpha-1", 80, "Ryzen 5 7600", "RTX 4060", 32);
var vip = new GamingPc("VIP-1", 140, "Core i7-14700", "RTX 4080", 64);
var ps = new GamingConsole("Lounge-1", 120, "PlayStation 5", 4, true);

Console.WriteLine("=== 1. Create та ReadAll ===");
devices.Create(pc);
devices.Create(vip);
devices.Create(ps);
PrintDevices(devices);

Console.WriteLine("\n=== 2. Read ===");
Console.WriteLine(devices.Read(vip.Id).Describe());

Console.WriteLine("\n=== 3. Update ===");
pc.PricePerHour = 90;
devices.Update(pc);
Console.WriteLine(devices.Read(pc.Id).Describe());

Console.WriteLine("\n=== 4. Remove ===");
devices.Remove(vip);
PrintDevices(devices);
try
{
    devices.Read(vip.Id);
}
catch (KeyNotFoundException ex)
{
    Console.WriteLine($"Читання видаленого: {ex.Message}");
}

Console.WriteLine("\n=== 5. Клієнт та сеанс ===");
var clients = new CrudService<Client>();
var client = new Client("Shadow", "+380501234567", 500);
clients.Create(client);
Console.WriteLine($"Клієнт {client.Nickname}, баланс {client.Balance} грн");
Console.WriteLine($"Вистачає на 3 год (метод розширення): {(client.CanAfford(ps, 3) ? "так" : "ні")}");

var session = new Session(client, ps, 3);
session.Finished += (s, total) =>
{
    client.Balance -= total;
    ps.IsAvailable = true;
    Console.WriteLine($"Подія Finished: сплачено {total} грн, залишок {client.Balance} грн");
};
ps.IsAvailable = false;
Console.WriteLine(ps.Describe());
session.Finish();
Console.WriteLine(ps.Describe());
Console.WriteLine($"Клієнтів створено (статичний метод): {Client.GetCount()}");

Console.WriteLine("\n=== 6. Save / Load ===");
devices.Save("devices.json");
Console.WriteLine(File.ReadAllText("devices.json"));
var loaded = new CrudService<Device>();
loaded.Load("devices.json");
Console.WriteLine("Завантажено з файлу:");
PrintDevices(loaded);

static void PrintDevices(ICrudService<Device> service)
{
    foreach (var device in service.ReadAll())
        Console.WriteLine($"  {device.Describe()}");
}
