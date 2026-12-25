using Microsoft.AspNetCore.SignalR;
using NorthPole.Api.Persistence;
using NorthPole.Core.Rooms;

namespace NorthPole.Api.Realtime;

/// <summary>
/// The heartbeat: 20 times a second, advance every room's timers and push any changed
/// views. Batching through here keeps clients consistent and caps message rates.
/// </summary>
public sealed class RoomTicker(RoomManager rooms, ConnectionRegistry registry, IHubContext<GameHub> hub, RoomSaver saver, ILogger<RoomTicker> log) : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(50);
    private DateTimeOffset _lastSweep = DateTimeOffset.UtcNow;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            foreach (var room in rooms.Rooms)
            {
                try
                {
                    room.Tick();
                    await PushAsync(room, stoppingToken);
                    saver.SaveIfChanged(room);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    log.LogError(ex, "Tick failed for room {Room}", room.Code);
                }
            }

            if (DateTimeOffset.UtcNow - _lastSweep > TimeSpan.FromMinutes(5))
            {
                _lastSweep = DateTimeOffset.UtcNow;
                foreach (var code in rooms.Sweep())
                {
                    saver.Forget(code);
                    log.LogInformation("Closed idle room {Room}", code);
                }
            }
        }
    }

    private async Task PushAsync(Room room, CancellationToken ct)
    {
        var snapshot = room.TakeSnapshot();
        if (snapshot is null) return;

        if (snapshot.HostEvents.Count > 0)
            await hub.Clients.Group(GameHub.HostGroup(room.Code)).SendAsync("events", snapshot.HostEvents, ct);

        if (snapshot.HostView is null) return;

        await hub.Clients.Group(GameHub.HostGroup(room.Code)).SendAsync("state", snapshot.HostView, ct);

        foreach (var (connectionId, info) in registry.InRoom(room.Code))
        {
            if (info.Role != ClientRole.Player || info.PlayerId is not { } pid) continue;
            if (snapshot.PlayerViews.TryGetValue(pid, out var view))
            {
                await hub.Clients.Client(connectionId).SendAsync("state", view, ct);
            }
            else
            {
                // Player was removed by the Head Elf.
                registry.Remove(connectionId);
                await hub.Clients.Client(connectionId).SendAsync("kicked", ct);
            }
        }
    }
}
