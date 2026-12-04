using System;

namespace LibrarieOnline.Models
{
    public class Notification
    {
        public int NotificationId { get; set; }

        public string UserId { get; set; } = string.Empty;

        public int? OrderId { get; set; }

        public int? BookId { get; set; }

        public string Message { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsRead { get; set; } = false;

        public bool IsResolved { get; set; } = false;

        public Order? Order { get; set; }
    }
}