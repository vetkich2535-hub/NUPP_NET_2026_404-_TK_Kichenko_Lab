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
