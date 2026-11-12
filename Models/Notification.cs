
using System;

namespace LibrarieOnline.Models
{
    public class Notification
    {
        public int NotificationId { get; set; }

        // Utilizatorul care primește notificarea.
        public string UserId { get; set; } = string.Empty;

        // Comanda pentru care este creată notificarea.
        public int OrderId { get; set; }

        // Mesajul afișat utilizatorului.
        public string Message { get; set; } = string.Empty;

        // Data creării notificării.
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Indică dacă utilizatorul a citit notificarea.
        public bool IsRead { get; set; } = false;

        // Relația cu comanda.
        public Order? Order { get; set; }
    }
}
