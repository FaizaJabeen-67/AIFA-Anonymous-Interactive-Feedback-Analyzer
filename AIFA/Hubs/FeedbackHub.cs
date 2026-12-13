
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace AIFA.Hubs
{
    [Authorize(Roles = "Professor,Admin")]
    public class FeedbackHub : Hub
    {
        public override async Task OnConnectedAsync()
        {
            var userId = Context.User?
                .FindFirstValue(ClaimTypes.NameIdentifier);

            if (!string.IsNullOrEmpty(userId))
            {
                // Each professor receives notifications
                // for their own courses.
                await Groups.AddToGroupAsync(
                    Context.ConnectionId,
                    $"professor-{userId}");
            }

            if (Context.User?.IsInRole("Admin") == true)
            {
                await Groups.AddToGroupAsync(
                    Context.ConnectionId,
                    "aifa-admins");
            }

            await base.OnConnectedAsync();
        }
    }
}
