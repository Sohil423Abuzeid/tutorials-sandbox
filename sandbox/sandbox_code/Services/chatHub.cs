using Microsoft.AspNetCore.SignalR;

namespace sandbox_code.Services
{
    public class chatHub:Hub
    {
        public async Task SendMessage(string name, string message)
        {
            Clients.All.SendAsync("recievemessage",name, message);
        }

    }
}
