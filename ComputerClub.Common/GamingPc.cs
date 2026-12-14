namespace ComputerClub.Common;

// Наслідування від Device
public class GamingPc : Device
{
    private static readonly string[] Cpus = { "Ryzen 5 7600", "Ryzen 7 7800X3D", "Core i5-13400", "Core i7-14700", "Core i9-14900K" };
    private static readonly string[] Gpus = { "RTX 4060", "RTX 4070", "RTX 4080", "RX 7800 XT", "RTX 4090" };
    private static readonly int[] RamOptions = { 16, 32, 64 };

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

    // ЛР2: новий ПК зі згенерованими даними (Random.Shared - thread safe)
    public static new GamingPc CreateNew()
    {
        var rnd = Random.Shared;
        var pc = new GamingPc(
            name: $"PC-{rnd.Next(1, 10_000)}",
            price: rnd.Next(60, 201),
            processor: Cpus[rnd.Next(Cpus.Length)],
            videoCard: Gpus[rnd.Next(Gpus.Length)],
            ramGb: RamOptions[rnd.Next(RamOptions.Length)]);
        pc.IsAvailable = rnd.Next(2) == 0;
        return pc;
    }
}
