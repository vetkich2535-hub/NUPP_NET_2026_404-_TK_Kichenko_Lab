namespace ComputerClub.Infrastructure.Models;

public class ClientModel : BaseModel
{
    public string Nickname { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public double Balance { get; set; }

    // один-до-одного
    public ClientProfileModel? Profile { get; set; }
    // один-до-багатьох
    public ICollection<SessionModel> Sessions { get; set; } = new List<SessionModel>();
    // багато-до-багатьох
    public ICollection<TournamentModel> Tournaments { get; set; } = new List<TournamentModel>();
}
