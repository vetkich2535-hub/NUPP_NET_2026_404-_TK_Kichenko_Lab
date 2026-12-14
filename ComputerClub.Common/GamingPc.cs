namespace ComputerClub.Common;

// Наслідування від Device
public class GamingPc : Device
{
    public string Processor { get; set; } = "";
    public string VideoCard { get; set; } = "";
    public int RamGb { get; set; }

    // Конструктор без параметрів
    public GamingPc() { }

    // Конструктор з викликом базового
    public GamingPc(string name, double price, string processor, string videoCard, int ramGb)
        : base(name, price)
    {
        Processor = processor;
        VideoCard = videoCard;
        RamGb = ramGb;
    }

    // Перевизначений метод
    public override string Describe() =>
        $"ПК {base.Describe()} ({Processor}, {VideoCard}, {RamGb} ГБ)";
}
