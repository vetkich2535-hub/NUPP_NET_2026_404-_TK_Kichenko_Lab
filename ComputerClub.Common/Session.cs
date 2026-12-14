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
}
