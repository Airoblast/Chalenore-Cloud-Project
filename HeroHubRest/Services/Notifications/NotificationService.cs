using Dapper;
using HeroHubRest.Classes;
using HeroHubRest.Hubs;
using HeroHubRest.Interfaces.Notifications;
using Microsoft.AspNetCore.SignalR;
using System.Data.SqlClient;
using HeroHubRest.Classes;
using SharedModels.DTO;
using System.Data;

namespace HeroHubRest.Services.Notifications
{
    public class NotificationService : INotificationService
    {
        private readonly IConfiguration _configuration;
        private readonly IHubContext<NotificationHub> _hubContext; // Inject Hub
        private readonly clsDatabase _db;
        public NotificationService(IConfiguration configuration, IHubContext<NotificationHub> hubContext, clsDatabase db)
        {
            _configuration = configuration;
            _hubContext = hubContext;
            _db = db;
        }

        private IDbConnection CreateConnection()
        {
            // 1. Get the string specifically by name
            string connString = _db.ConnectionString();

            // 2. Safety check (Optional but helpful for debugging)
            if (string.IsNullOrEmpty(connString))
            {
                throw new Exception("Connection string 'DefaultConnection' not found in appsettings.json");
            }

            return new SqlConnection(connString);
        }

        public async Task<List<NotificationItemDto>> GetUnreadNotificationsAsync(string userId)
        {
            // YOUR SPECIFIC QUERY
            var sql = @"
            WITH RecursiveUserHierarchy AS (
                -- Base case: The logged-in user
                SELECT ID AS UserID, Role, 1 AS Level FROM dbo.PWords WHERE ID = @UserID
                UNION ALL
                -- Recursive case: Find all children
                SELECT uh.ChildID AS UserID, child.Role, ruh.Level + 1 AS Level
                FROM dbo.UserHierarchy uh
                INNER JOIN RecursiveUserHierarchy ruh ON uh.ParentID = ruh.UserID
                INNER JOIN dbo.PWords child ON uh.ChildID = child.ID
            )
            SELECT 
                N.NotificationId, 
                N.ApplicationId, 
                N.Title, 
                N.DetailMessage, 
                N.TargetUrl, 
                N.CreatedAt, 
                N.IsRead, 
                N.Type
            FROM Notifications N
            INNER JOIN ApplicationData ad ON ad.ApplicationID = N.ApplicationId 
            CROSS JOIN (SELECT TOP 1 Role FROM dbo.PWords WHERE ID = @UserID) viewer
            WHERE 
                N.IsRead = 0 AND
                (
                    viewer.Role = 'Admin' OR
                    ad.CreatedByUserID IN (SELECT UserID FROM RecursiveUserHierarchy) OR 
                    (ad.Dealer_code IN (SELECT CONVERT(NVARCHAR(50), UserID) FROM RecursiveUserHierarchy))
                )";

            using var connection = CreateConnection();
            var result = await connection.QueryAsync<NotificationItemDto>(sql, new { UserID = userId });
            return result.ToList();
        }

        public async Task<bool> CreateNotificationAsync(NotificationItemDto notification)
        {
            // 1. Insert the Notification (Existing Code)
            var sqlInsert = @"
            INSERT INTO Notifications (ApplicationId, Title, DetailMessage, TargetUrl, CreatedAt, IsRead, Type, Platform)
            VALUES (@ApplicationId, @Title, @DetailMessage, @TargetUrl, GETDATE(), 0, @Type, @Platform);
            SELECT CAST(SCOPE_IDENTITY() as int);"; // Return the new ID

            using var connection = CreateConnection();
            var newNotificationId = await connection.ExecuteScalarAsync<int>(sqlInsert, notification);

            if (newNotificationId > 0 && notification.Platform == "Wizard")
            {
                notification.NotificationId = newNotificationId; // Update DTO with ID

                // 2. NEW: Find who needs to be notified (Consultant, Dealer, Rep)
                // We reuse the logic from your ApplicationData table joins
                var sqlFindUsers = @"
                SELECT Consultent.ID as C_ID, Dealer.ID as D_ID, Rep.ID as R_ID
                FROM ApplicationData
                LEFT JOIN PWords AS Consultent ON ApplicationData.Dealer_code = Consultent.ConsultentID 
                LEFT JOIN PWords AS Dealer ON ApplicationData.Dealer_code = Dealer.DealerID 
                LEFT JOIN PWords AS Rep ON ApplicationData.Dealer_code = Rep.RepID
                WHERE ApplicationData.ApplicationID = @AppId";

                var involvedUsers = await connection.QueryFirstOrDefaultAsync(sqlFindUsers, new { AppId = notification.ApplicationId });

                if (involvedUsers != null)
                {
                    // Create a list of User IDs to notify
                    var userIdsToNotify = new List<string>();
                    if (involvedUsers.C_ID != null) userIdsToNotify.Add((string)involvedUsers.C_ID);
                    if (involvedUsers.D_ID != null) userIdsToNotify.Add((string)involvedUsers.D_ID);
                    if (involvedUsers.R_ID != null) userIdsToNotify.Add((string)involvedUsers.R_ID);

                    // 3. Push to SignalR Groups
                    foreach (var uid in userIdsToNotify.Distinct())
                    {
                        // Send the full object so the UI updates instantly without re-fetching
                        await _hubContext.Clients.Group($"User_{uid}")
                            .SendAsync("ReceiveNotification", notification);
                    }
                }
                return true;
            }
            return false;
        }

        public async Task SendTestNotificationAsync(string userId, string message)
        {
            // 1. Create a dummy notification object
            var testNotif = new NotificationItemDto
            {
                NotificationId = 99999, // Fake ID
                ApplicationId = 0,
                Title = "SignalR Test",
                DetailMessage = message,
                TargetUrl = "#",
                CreatedAt = DateTime.Now,
                IsRead = false,
                Type = NotificationType.ApplicationStatusUpdate
            };

            // 2. Log it for debugging
            Console.WriteLine($"[Test] Pushing test message to Group: User_{userId}");

            // 3. Push directly to the specific user group
            await _hubContext.Clients.Group($"User_{userId}")
                .SendAsync("ReceiveNotification", testNotif);
        }
        public async Task<List<NotificationItemDto>> GetUserNotificationsAsync(string userId)
        {
            var sql = @"
        WITH RecursiveUserHierarchy AS (
            -- Base case: The logged-in user
            SELECT ID AS UserID, Role, 1 AS Level FROM dbo.PWords WHERE ID = @UserID
            UNION ALL
            -- Recursive case: Find all children
            SELECT uh.ChildID AS UserID, child.Role, ruh.Level + 1 AS Level
            FROM dbo.UserHierarchy uh
            INNER JOIN RecursiveUserHierarchy ruh ON uh.ParentID = ruh.UserID
            INNER JOIN dbo.PWords child ON uh.ChildID = child.ID
        )
        SELECT 
            N.NotificationId, N.ApplicationId, N.Title, N.DetailMessage, 
            N.TargetUrl, N.CreatedAt, N.IsRead, N.Type
        FROM Notifications N
        INNER JOIN ApplicationData ad ON ad.ApplicationID = N.ApplicationId 
        CROSS JOIN (SELECT TOP 1 Role FROM dbo.PWords WHERE ID = @UserID) viewer
        WHERE 
            (
                viewer.Role = 'Admin' OR
                ad.CreatedByUserID IN (SELECT UserID FROM RecursiveUserHierarchy) OR 
                (ad.Dealer_code IN (SELECT CONVERT(NVARCHAR(50), UserID) FROM RecursiveUserHierarchy))
            )
        ORDER BY N.CreatedAt DESC"; // Gets ALL (Read and Unread)

            using var connection = CreateConnection();
            var result = await connection.QueryAsync<NotificationItemDto>(sql, new { UserID = userId });
            return result.ToList();
        }

        public async Task<bool> MarkAsReadAsync(int notificationId)
        {
            var sql = "UPDATE Notifications SET IsRead = 1 WHERE NotificationId = @Id";
            using var connection = CreateConnection();
            return await connection.ExecuteAsync(sql, new { Id = notificationId }) > 0;
        }

        public async Task<bool> MarkAllAsReadApplicationAsync(string ApplicationID, string Platform)
        {
            var sql = "UPDATE Notifications SET IsRead = 1 WHERE ApplicationID = @Id AND Platform = @platform";
            using var connection = CreateConnection();
            return await connection.ExecuteAsync(sql, new { Id = ApplicationID, platform = Platform }) > 0;
        }

        // New helper to mark all as read for the user based on your logic
        public async Task<bool> MarkAllAsReadAsync(string userId)
        {
            // Logic: Find notifications linked to this user (reuse logic from select) and update them
            var sql = @"
            WITH RecursiveUserHierarchy AS (
                -- Base case: The logged-in user
                SELECT ID AS UserID, Role, 1 AS Level FROM dbo.PWords WHERE ID = @UserID
                UNION ALL
                -- Recursive case: Find all children
                SELECT uh.ChildID AS UserID, child.Role, ruh.Level + 1 AS Level
                FROM dbo.UserHierarchy uh
                INNER JOIN RecursiveUserHierarchy ruh ON uh.ParentID = ruh.UserID
                INNER JOIN dbo.PWords child ON uh.ChildID = child.ID
            )
            UPDATE N
            SET N.IsRead = 1
            FROM Notifications N
            INNER JOIN ApplicationData ad ON ad.ApplicationID = N.ApplicationId
            CROSS JOIN (SELECT TOP 1 Role FROM dbo.PWords WHERE ID = @UserID) viewer
            WHERE 
                N.IsRead = 0 AND
                (
                    viewer.Role = 'Admin' OR
                    ad.CreatedByUserID IN (SELECT UserID FROM RecursiveUserHierarchy) OR 
                    (ad.Dealer_code IN (SELECT CONVERT(NVARCHAR(50), UserID) FROM RecursiveUserHierarchy))
                )";

            using var connection = CreateConnection();
            return await connection.ExecuteAsync(sql, new { UserID = userId }) > 0;
        }

        public async Task<bool> DeleteNotificationAsync(int notificationId)
        {
            var sql = "DELETE FROM Notifications WHERE NotificationId = @Id";
            using var connection = CreateConnection();
            return await connection.ExecuteAsync(sql, new { Id = notificationId }) > 0;
        }

    }
}
