namespace ComputerClub.Common;

// Інтерфейс: кожна сутність має ідентифікатор
public interface IEntity
{
    Guid Id { get; set; }
}
