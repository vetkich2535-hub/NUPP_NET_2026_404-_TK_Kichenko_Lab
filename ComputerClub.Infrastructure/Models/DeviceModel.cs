namespace ComputerClub.Infrastructure.Models;

public abstract class DeviceModel : BaseModel
{
    public string Name { get; set; } = string.Empty;
    public double PricePerHour { get; set; }
    public bool IsAvailable { get; set; } = true;

    // один-до-багатьох: пристрій -> сеанси
    public ICollection<SessionModel> Sessions { get; set; } = new List<SessionModel>();
}
