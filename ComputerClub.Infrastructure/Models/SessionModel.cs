namespace ComputerClub.Infrastructure.Models;

public class SessionModel : BaseModel
{
    public double PricePerHour { get; set; }
    public int Hours { get; set; }
    public bool IsFinished { get; set; }

    public int ClientId { get; set; }
    public ClientModel Client { get; set; } = null!;
    public int DeviceId { get; set; }
    public DeviceModel Device { get; set; } = null!;
}
