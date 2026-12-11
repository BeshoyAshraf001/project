using BLL.Services.MobileAdvisor;
using DAL.Role;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace WebApplicationIdentity.Hubs;
/// <summary>
/// Coordinates real-time consultation Chat connections and client communication.
/// </summary>
[Authorize]
public class ConsultationChatHub(IConsultationService accessService) : Hub
{
    public override async Task OnConnectedAsync()
    {
        if (!string.IsNullOrWhiteSpace(Context.UserIdentifier))
        {
            await Groups.AddToGroupAsync(
                Context.ConnectionId,
                GetUserGroupName(Context.UserIdentifier)
            );
        }

        if (Context.User?.IsInRole(AppRolesExtensions.Admin) == true)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, AdminsGroupName);
        }

        await base.OnConnectedAsync();
    }

    /// <summary>
    /// Executes the join Consultation operation for consultation Chat Hub.
    /// </summary>
    public async Task JoinConsultation(string consultationId)
    {
        var userId = Context.UserIdentifier;

        if (string.IsNullOrEmpty(userId))
            throw new HubException("Unauthorized.");

        var canAccess = await accessService.CanAccessAsync(userId, consultationId);

        if (!canAccess)
            throw new HubException("Access denied.");

        await Groups.AddToGroupAsync(Context.ConnectionId, GetGroupName(consultationId));
    }

    /// <summary>
    /// Executes the leave Consultation operation for consultation Chat Hub.
    /// </summary>
    public async Task LeaveConsultation(string consultationId)
    {
        var userId = Context.UserIdentifier;
        if (string.IsNullOrEmpty(userId) || !await accessService.CanAccessAsync(userId, consultationId))
            throw new HubException("Access denied.");

        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GetGroupName(consultationId));
    }

    /// <summary>
    /// Returns group Name as part of the consultation Chat Hub workflow.
    /// </summary>
    public static string GetGroupName(string consultationId) => $"consultation:{consultationId}";

    /// <summary>
    /// Returns the private notification group for one authenticated user.
    /// </summary>
    public static string GetUserGroupName(string userId) => $"user:{userId}";

    /// <summary>
    /// SignalR group for all connected admin users.
    /// </summary>
    public const string AdminsGroupName = "admins";
}
