namespace ComputerClub.Common;

public static class ClientExtensions
{
    // Метод розширення: чи вистачає грошей на сеанс
    public static bool CanAfford(this Client client, Device device, int hours) =>
        client.Balance >= device.PricePerHour * hours;
}
