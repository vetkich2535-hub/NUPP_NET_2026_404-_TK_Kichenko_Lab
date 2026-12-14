using ComputerClub.Common;
using ComputerClub.Infrastructure.Models;
using Microsoft.EntityFrameworkCore;

namespace ComputerClub.Infrastructure.Mappers;

public class DeviceMapper : IModelMapper<Device, DeviceModel>
{
    public Task<DeviceModel> ToModelAsync(Device d)
    {
        DeviceModel model = d switch
        {
            GamingPc => new GamingPcModel(),
            GamingConsole => new GamingConsoleModel(),
            _ => throw new NotSupportedException($"Невідомий тип пристрою {d.GetType().Name}")
        };
        model.PublicId = d.Id;
        return ApplyAsync(d, model).ContinueWith(_ => model);
    }

    public Task ApplyAsync(Device d, DeviceModel m)
    {
        m.Name = d.Name;
        m.PricePerHour = d.PricePerHour;
        m.IsAvailable = d.IsAvailable;

        if (d is GamingPc pc && m is GamingPcModel pm)
        {
            pm.Processor = pc.Processor;
            pm.VideoCard = pc.VideoCard;
            pm.RamGb = pc.RamGb;
        }
        else if (d is GamingConsole gc && m is GamingConsoleModel cm)
        {
            cm.Model = gc.Model;
            cm.GamepadCount = gc.GamepadCount;
            cm.HasVr = gc.HasVr;
        }
        return Task.CompletedTask;
    }

    public Device ToDomain(DeviceModel m) => m switch
    {
        GamingPcModel pm => new GamingPc(pm.Name, pm.PricePerHour, pm.Processor, pm.VideoCard, pm.RamGb)
            { Id = pm.PublicId, IsAvailable = pm.IsAvailable },
        GamingConsoleModel cm => new GamingConsole(cm.Name, cm.PricePerHour, cm.Model, cm.GamepadCount, cm.HasVr)
            { Id = cm.PublicId, IsAvailable = cm.IsAvailable },
        _ => throw new NotSupportedException($"Невідома модель {m.GetType().Name}")
    };
}

public class ClientMapper : IModelMapper<Client, ClientModel>
{
    public Task<ClientModel> ToModelAsync(Client c) => Task.FromResult(new ClientModel
    {
        PublicId = c.Id,
        Nickname = c.Nickname,
        Phone = c.Phone,
        Balance = c.Balance,
        // зв'язок один-до-одного: профіль створюється разом із клієнтом
        Profile = new ClientProfileModel { Email = $"{c.Nickname.ToLower()}@clubmail.com" }
    });

    public Task ApplyAsync(Client c, ClientModel m)
    {
        m.Nickname = c.Nickname;
        m.Phone = c.Phone;
        m.Balance = c.Balance;
        return Task.CompletedTask;
    }

    public Client ToDomain(ClientModel m) =>
        new Client(m.Nickname, m.Phone, m.Balance) { Id = m.PublicId };
}

/// <summary>У доменній моделі сеанс посилається на Guid, у БД - на int-ключі, тому потрібен контекст.</summary>
public class SessionMapper : IModelMapper<Session, SessionModel>
{
    private readonly ComputerClubContext _context;
    public SessionMapper(ComputerClubContext context) => _context = context;

    public async Task<SessionModel> ToModelAsync(Session s)
    {
        var model = new SessionModel { PublicId = s.Id };
        await ApplyAsync(s, model);
        return model;
    }

    public async Task ApplyAsync(Session s, SessionModel m)
    {
        m.ClientId = await _context.Clients.Where(c => c.PublicId == s.ClientId)
            .Select(c => (int?)c.Id).FirstOrDefaultAsync()
            ?? throw new KeyNotFoundException("Клієнта для сеансу не знайдено.");
        m.DeviceId = await _context.Devices.Where(d => d.PublicId == s.DeviceId)
            .Select(d => (int?)d.Id).FirstOrDefaultAsync()
            ?? throw new KeyNotFoundException("Пристрій для сеансу не знайдено.");
        m.PricePerHour = s.PricePerHour;
        m.Hours = s.Hours;
        m.IsFinished = s.IsFinished;
    }

    // репозиторій для сеансів підвантажує Client і Device (Include)
    public Session ToDomain(SessionModel m) => new Session
    {
        Id = m.PublicId,
        ClientId = m.Client.PublicId,
        DeviceId = m.Device.PublicId,
        PricePerHour = m.PricePerHour,
        Hours = m.Hours,
        IsFinished = m.IsFinished
    };
}
