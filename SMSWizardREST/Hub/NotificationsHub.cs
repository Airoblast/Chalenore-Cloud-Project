using Microsoft.AspNetCore.SignalR;

public class NotificationsHub : Hub<INotificationClient>
{
    public override async Task OnConnectedAsync()
    {
        await Clients.Client(Context.ConnectionId).ReceiveNotification(
            $"Thank you for connesting {Context.User?.Identity?.Name}");
        await base.OnConnectedAsync();
    }
}


public interface INotificationClient
{
    Task ReceiveNotification(string message);
}