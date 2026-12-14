namespace ComputerClub.Infrastructure.Models;

/// <summary>Спільна основа: int Id - первинний ключ БД, PublicId - Guid з доменної моделі.</summary>
public abstract class BaseModel
{
    public int Id { get; set; }
    public Guid PublicId { get; set; } = Guid.NewGuid();
}
