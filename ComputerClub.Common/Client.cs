namespace ComputerClub.Common;

public class Client : IEntity
{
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
    public Client() => _count++;

    // Конструктор з параметрами
    public Client(string nickname, string phone, double balance) : this()
    {
        Nickname = nickname;
        Phone = phone;
        Balance = balance;
    }

    // Статичний метод
    public static int GetCount() => _count;
}
