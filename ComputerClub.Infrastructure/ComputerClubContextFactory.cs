using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ComputerClub.Infrastructure;

/// <summary>Потрібна лише для команд dotnet ef (міграції).</summary>
public class ComputerClubContextFactory : IDesignTimeDbContextFactory<ComputerClubContext>
{
    public ComputerClubContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ComputerClubContext>()
            .UseSqlite("Data Source=computerclub.db")
            .Options;
        return new ComputerClubContext(options);
    }
}
