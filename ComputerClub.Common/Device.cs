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
