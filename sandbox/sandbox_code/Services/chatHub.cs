using Microsoft.AspNetCore.SignalR;

namespace sandbox_code.Services
{
    public class chatHub : Hub
    {
        public async Task SendMessage(string name, string message)
        {
            Clients.All.SendAsync("recievemessage", name, message);
        }

        public override async Task OnConnectedAsync()
        {
            Console.WriteLine(Context.ConnectionId);
            Console.WriteLine(Context.UserIdentifier);
            Console.WriteLine("WORKING");

            await base.OnConnectedAsync();

        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            Console.WriteLine(Context.ConnectionId);
            Console.WriteLine(Context.UserIdentifier);
            Console.WriteLine("WORKING");

            await base.OnDisconnectedAsync(exception);
        }

    }
}
