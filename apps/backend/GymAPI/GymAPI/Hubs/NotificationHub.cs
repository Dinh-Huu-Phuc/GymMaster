using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace GymAPI.Hubs
{
    [Authorize]
    public class NotificationHub : Hub
    {
        private static readonly Dictionary<int, List<string>> UserConnections = new();
        private static readonly Dictionary<int, List<string>> StaffConnections = new();

        public override async Task OnConnectedAsync()
        {
            var userIdClaim = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var roleClaim = Context.User?.FindFirst(ClaimTypes.Role)?.Value;
            
            if (int.TryParse(userIdClaim, out int userId))
            {
                // Add connection to user connections list
                if (!UserConnections.ContainsKey(userId))
                {
                    UserConnections[userId] = new List<string>();
                }
                UserConnections[userId].Add(Context.ConnectionId);
                
                Console.WriteLine($"🔌 [SignalR] User {userId} connected with ConnectionId: {Context.ConnectionId}");
                
                // Join user-specific group
                await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{userId}");
                
                // Check if user is admin
                if (roleClaim == "Admin")
                {
                    await Groups.AddToGroupAsync(Context.ConnectionId, "admins");
                    Console.WriteLine($"👑 [SignalR] Admin {userId} joined admin group");
                }
                
                // Check if user is staff/PT
                if (roleClaim == "Staff" || roleClaim == "PT")
                {
                    // Add to staff connections
                    if (!StaffConnections.ContainsKey(userId))
                    {
                        StaffConnections[userId] = new List<string>();
                    }
                    StaffConnections[userId].Add(Context.ConnectionId);
                    
                    // Join staff-specific room
                    await Groups.AddToGroupAsync(Context.ConnectionId, $"staff_{userId}");
                    Console.WriteLine($"💪 [SignalR] Staff/PT {userId} joined staff room: staff_{userId}");
                }
            }
            
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var userIdClaim = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var roleClaim = Context.User?.FindFirst(ClaimTypes.Role)?.Value;
            
            if (int.TryParse(userIdClaim, out int userId))
            {
                // Remove from user connections
                if (UserConnections.ContainsKey(userId))
                {
                    UserConnections[userId].Remove(Context.ConnectionId);
                    if (UserConnections[userId].Count == 0)
                    {
                        UserConnections.Remove(userId);
                    }
                }
                
                // Remove from staff connections if staff
                if (roleClaim == "Staff" || roleClaim == "PT")
                {
                    if (StaffConnections.ContainsKey(userId))
                    {
                        StaffConnections[userId].Remove(Context.ConnectionId);
                        if (StaffConnections[userId].Count == 0)
                        {
                        StaffConnections.Remove(userId);
                        }
                    }
                }
                
                Console.WriteLine($"🔌 [SignalR] User {userId} disconnected (ConnectionId: {Context.ConnectionId})");
            }
            
            await base.OnDisconnectedAsync(exception);
        }

        // Get all connection IDs for a specific user (supports multiple devices)
        public static List<string> GetUserConnectionIds(int userId)
        {
            return UserConnections.TryGetValue(userId, out var connectionIds) ? connectionIds : new List<string>();
        }

        // Get all connection IDs for a specific staff member (supports multiple devices)
        public static List<string> GetStaffConnectionIds(int staffId)
        {
            return StaffConnections.TryGetValue(staffId, out var connectionIds) ? connectionIds : new List<string>();
        }

        // Check if user is online
        public static bool IsUserOnline(int userId)
        {
            return UserConnections.ContainsKey(userId) && UserConnections[userId].Count > 0;
        }

        // Check if staff is online
        public static bool IsStaffOnline(int staffId)
        {
            return StaffConnections.ContainsKey(staffId) && StaffConnections[staffId].Count > 0;
        }

        // Get total online users count
        public static int GetOnlineUsersCount()
        {
            return UserConnections.Count;
        }

        // Get total online staff count
        public static int GetOnlineStaffCount()
        {
            return StaffConnections.Count;
        }
    }
}
