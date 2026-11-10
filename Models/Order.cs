
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibrarieOnline.Models
{
    public class Order
    {
        public int OrderId { get; set; }

        [Required]
        public DateTime OrderDate { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        // Utilizatorul care a plasat comanda
        public string? UserId { get; set; }

        // Relația cu produsele comandate
        public ICollection<OrderItem> OrderItems { get; set; }
            = new List<OrderItem>();
    }
}
