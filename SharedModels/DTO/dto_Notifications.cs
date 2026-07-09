using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels.DTO
{
    public class dto_Notifications
    {
        public int NotificationId { get; set; }
        public string UserId { get; set; }
        public string Message { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsRead { get; set; }
    }

    public class NotificationItemDto
    {
        public int NotificationId { get; set; }
        public int ApplicationId { get; set; }
        public string Title { get; set; } // e.g., "New Note Received" or "Status Update"
        public string DetailMessage { get; set; } // The body of the notification
        public string TargetUrl { get; set; } // URL to navigate to when clicked
        public DateTime CreatedAt { get; set; }
        public string Platform { get; set; } 
        public bool IsRead { get; set; }
        public NotificationType Type { get; set; }
    }

    public enum NotificationType
    {
        ApplicationStatusUpdate, // E.g., Approved, Declined, Under Review
        NewNote,                 // New message in Vetting Notes
        SystemAlert              // General system or administrative message
    }
}
