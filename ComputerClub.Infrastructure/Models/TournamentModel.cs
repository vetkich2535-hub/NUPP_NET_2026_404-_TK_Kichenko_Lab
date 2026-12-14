namespace ComputerClub.Infrastructure.Models;

public class TournamentModel : BaseModel
{
    public string Title { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public double PrizePool { get; set; }

    public ICollection<ClientModel> Clients { get; set; } = new List<ClientModel>();
}
