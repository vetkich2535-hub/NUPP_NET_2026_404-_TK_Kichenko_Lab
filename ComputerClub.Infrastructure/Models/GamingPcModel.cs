namespace ComputerClub.Infrastructure.Models;

public class GamingPcModel : DeviceModel
{
    public string Processor { get; set; } = string.Empty;
    public string VideoCard { get; set; } = string.Empty;
    public int RamGb { get; set; }
}
