namespace ComputerClub.Infrastructure.Models;

public class GamingConsoleModel : DeviceModel
{
    public string Model { get; set; } = string.Empty;
    public int GamepadCount { get; set; }
    public bool HasVr { get; set; }
}
