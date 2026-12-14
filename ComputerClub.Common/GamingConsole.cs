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
