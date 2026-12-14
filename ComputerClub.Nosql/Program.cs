using ComputerClub.Infrastructure.Models;
using ComputerClub.Nosql;
using MongoDB.Driver;

var db = new MongoClient("mongodb://localhost:27017").GetDatabase("ComputerClub");
var pcs = new MongoRepository<GamingPcModel>(db);

await pcs.AddAsync(new GamingPcModel { Name = "PC-Mongo-1", PricePerHour = 100, Processor = "Ryzen 5 7600", VideoCard = "RTX 4060", RamGb = 32 });
await pcs.AddAsync(new GamingPcModel { Name = "PC-Mongo-2", PricePerHour = 140, Processor = "Core i7-14700", VideoCard = "RTX 4080", RamGb = 64 });

foreach (var pc in await pcs.GetAllAsync())
    Console.WriteLine($"[{pc.Id}] {pc.Name} - {pc.PricePerHour} грн/год");

var one = await pcs.GetByIdAsync(1);
one.PricePerHour = 111;
await pcs.Update(one);
await pcs.Delete(await pcs.GetByIdAsync(2));
Console.WriteLine("Після Update/Delete:");
foreach (var pc in await pcs.GetAllAsync()) Console.WriteLine($"[{pc.Id}] {pc.Name} - {pc.PricePerHour}");
