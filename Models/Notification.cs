
using System;

namespace LibrarieOnline.Models
{
    public class Notification
    {
        public int NotificationId { get; set; }

        // Utilizatorul care primeste notificarea.
        public string UserId { get; set; } = string.Empty;

        // Comanda pentru care este creata notificarea.
        public int OrderId { get; set; }

        // Cartea asociata notificarii.
        // Nullable pentru compatibilitate cu notificarile vechi.
        public int? BookId { get; set; }

        // Mesajul afisat utilizatorului.
        public string Message { get; set; } = string.Empty;

        // Data crearii notificarii.
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Indica daca notificarea a fost citita.
        public bool IsRead { get; set; } = false;

        // Relatia cu comanda.
        public Order? Order { get; set; }
    }
}
