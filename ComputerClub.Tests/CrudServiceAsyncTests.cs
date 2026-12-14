using ComputerClub.Common;


using Xunit;

namespace ComputerClub.Tests;

public class CrudServiceAsyncTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"cc_test_{Guid.NewGuid()}.json");

    private CrudServiceAsync<Device> Create() => new(_path);

    public void Dispose()
    {
        if (File.Exists(_path)) File.Delete(_path);
        if (File.Exists(_path + ".tmp")) File.Delete(_path + ".tmp");
    }

    [Fact]
    public async Task Create_NewElement_ReturnsTrue() =>
        Assert.True(await Create().CreateAsync(GamingPc.CreateNew()));

    [Fact]
    public async Task Create_DuplicateId_ReturnsFalse()
    {
        var s = Create();
        var pc = GamingPc.CreateNew();
        await s.CreateAsync(pc);
        Assert.False(await s.CreateAsync(pc));
    }

    [Fact]
    public async Task Create_Null_Throws() =>
        await Assert.ThrowsAsync<ArgumentNullException>(() => Create().CreateAsync(null!));

    [Fact]
    public async Task Read_Existing_ReturnsElement()
    {
        var s = Create();
        var pc = GamingPc.CreateNew();
        await s.CreateAsync(pc);
        Assert.Same(pc, await s.ReadAsync(pc.Id));
    }

    [Fact]
    public async Task Read_Missing_ReturnsNull() =>
        Assert.Null(await Create().ReadAsync(Guid.NewGuid()));

    [Fact]
    public async Task ReadAll_ReturnsAllElements()
    {
        var s = Create();
        for (int i = 0; i < 10; i++) await s.CreateAsync(Device.CreateNew());
        Assert.Equal(10, (await s.ReadAllAsync()).Count());
    }

    [Fact]
    public async Task ReadAll_Pagination_ReturnsCorrectPages()
    {
        var s = Create();
        for (int i = 0; i < 25; i++) await s.CreateAsync(Device.CreateNew());

        var p1 = (await s.ReadAllAsync(1, 10)).ToList();
        var p2 = (await s.ReadAllAsync(2, 10)).ToList();
        var p3 = (await s.ReadAllAsync(3, 10)).ToList();
        var p4 = (await s.ReadAllAsync(4, 10)).ToList();

        Assert.Equal(10, p1.Count);
        Assert.Equal(10, p2.Count);
        Assert.Equal(5, p3.Count);
        Assert.Empty(p4);
        Assert.Empty(p1.Select(x => x.Id).Intersect(p2.Select(x => x.Id)));
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    [InlineData(-1, 5)]
    public async Task ReadAll_InvalidPaging_Throws(int page, int amount) =>
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Create().ReadAllAsync(page, amount));

    [Fact]
    public async Task Update_Existing_ReplacesElement()
    {
        var s = Create();
        var pc = GamingPc.CreateNew();
        await s.CreateAsync(pc);

        var updated = GamingPc.CreateNew();
        updated.Id = pc.Id;
        updated.Name = "Updated";

        Assert.True(await s.UpdateAsync(updated));
        Assert.Equal("Updated", (await s.ReadAsync(pc.Id)).Name);
    }

    [Fact]
    public async Task Update_Missing_ReturnsFalse() =>
        Assert.False(await Create().UpdateAsync(GamingPc.CreateNew()));

    [Fact]
    public async Task Remove_Existing_ReturnsTrueAndDeletes()
    {
        var s = Create();
        var console = GamingConsole.CreateNew();
        await s.CreateAsync(console);

        Assert.True(await s.RemoveAsync(console));
        Assert.Null(await s.ReadAsync(console.Id));
    }

    [Fact]
    public async Task Remove_Missing_ReturnsFalse() =>
        Assert.False(await Create().RemoveAsync(GamingConsole.CreateNew()));

    [Fact]
    public async Task SaveAndLoad_RestoresConcreteDeviceTypes()
    {
        var s = Create();
        var pc = GamingPc.CreateNew();
        var console = GamingConsole.CreateNew();
        await s.CreateAsync(pc);
        await s.CreateAsync(console);
        Assert.True(await s.SaveAsync());

        var loaded = Create();
        Assert.IsType<GamingPc>(await loaded.ReadAsync(pc.Id));
        Assert.IsType<GamingConsole>(await loaded.ReadAsync(console.Id));
        Assert.Equal(pc.Processor, ((GamingPc)await loaded.ReadAsync(pc.Id)).Processor);
    }

    [Fact]
    public async Task ParallelCreate_AllElementsAdded()
    {
        var s = Create();
        await Parallel.ForEachAsync(Enumerable.Range(0, 2000), async (_, _) =>
            await s.CreateAsync(Device.CreateNew()));
        Assert.Equal(2000, s.Count());
    }

    [Fact]
    public async Task ParallelSave_DoesNotCorruptFile()
    {
        var s = Create();
        for (int i = 0; i < 200; i++) await s.CreateAsync(Device.CreateNew());

        var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => s.SaveAsync()));
        Assert.All(results, r => Assert.True(r));
        Assert.Equal(200, Create().Count());
    }

    [Fact]
    public async Task Enumerator_IteratesOverSnapshot()
    {
        var s = Create();
        for (int i = 0; i < 5; i++) await s.CreateAsync(Device.CreateNew());

        foreach (var _ in s)   // зміна колекції під час foreach не кидає виняток
            await s.CreateAsync(Device.CreateNew());

        Assert.Equal(10, s.Count());
    }

    [Fact]
    public async Task Client_ParallelCreate_CounterIsAccurate()
    {
        int before = Client.GetCount();
        var s = new CrudServiceAsync<Client>(_path + ".clients");
        await Parallel.ForEachAsync(Enumerable.Range(0, 1000), async (_, _) =>
            await s.CreateAsync(Client.CreateNew()));
        Assert.Equal(before + 1000, Client.GetCount());
    }

    [Fact]
    public void CreateNew_GeneratesValidData()
    {
        var session = Session.CreateNew();
        Assert.NotEqual(Guid.Empty, session.Id);
        Assert.InRange(session.Hours, 1, 12);
        Assert.InRange(GamingPc.CreateNew().RamGb, 16, 64);
    }
}
