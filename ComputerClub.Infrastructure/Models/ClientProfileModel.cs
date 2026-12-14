namespace ComputerClub.Infrastructure.Models;

public class ClientProfileModel : BaseModel
{
    public string Email { get; set; } = string.Empty;
    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;

    public int ClientId { get; set; }
    public ClientModel Client { get; set; } = null!;
}
