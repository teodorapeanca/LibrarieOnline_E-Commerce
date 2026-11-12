
using System.ComponentModel.DataAnnotations;

namespace LibrarieOnline.Models
{
    public class OrderItem
    {
        public int OrderItemId { get; set; }

        public int OrderId { get; set; }

        public int BookId { get; set; }

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        // Indică dacă produsul a fost comandat
        // integral sau parțial prin precomandă.
        public bool IsPreorder { get; set; } = false;

        // Numărul de exemplare care așteaptă
        // să fie acoperite prin reaprovizionare.
        public int PendingQuantity { get; set; } = 0;

        // Relații
        public Order? Order { get; set; }

        public Book? Book { get; set; }
    }
}
