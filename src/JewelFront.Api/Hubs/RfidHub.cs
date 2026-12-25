using JewelFront.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace JewelFront.Api.Hubs;

[Authorize]
public class RfidHub : Hub
{
    public Task JoinBranch(string branchId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, $"branch:{branchId}");

    public Task LeaveBranch(string branchId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, $"branch:{branchId}");
}

public sealed class SignalRRfidNotifier : IRfidRealtimeNotifier
{
    private readonly IHubContext<RfidHub> _hub;

    public SignalRRfidNotifier(IHubContext<RfidHub> hub)
    {
        _hub = hub;
    }

    public Task BroadcastTagScannedAsync(Guid branchId, object payload, CancellationToken cancellationToken = default) =>
        _hub.Clients.Group($"branch:{branchId}").SendAsync("TagScanned", payload, cancellationToken);

    public Task BroadcastAuditCompletedAsync(Guid branchId, object payload, CancellationToken cancellationToken = default) =>
        _hub.Clients.Group($"branch:{branchId}").SendAsync("AuditCompleted", payload, cancellationToken);

    public Task BroadcastEstimatePushedAsync(Guid branchId, object payload, CancellationToken cancellationToken = default) =>
        _hub.Clients.Group($"branch:{branchId}").SendAsync("EstimatePushed", payload, cancellationToken);
}
