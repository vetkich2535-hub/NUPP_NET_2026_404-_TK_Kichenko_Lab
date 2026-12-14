namespace ComputerClub.Common;

// Наслідування від Device
public class GamingConsole : Device
{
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
}
