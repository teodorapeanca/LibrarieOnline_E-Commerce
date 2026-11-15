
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

        // Utilizatorul care a plasat comanda.
        public string? UserId { get; set; }

        // Modalitatea de livrare: Domiciliu sau Easybox.
        [MaxLength(20)]
        public string? DeliveryMethod { get; set; }

        // Adresa de livrare sau locatia easybox-ului.
        [MaxLength(500)]
        public string? DeliveryAddress { get; set; }

        // Modalitatea de plata: Ramburs sau Card.
        [MaxLength(20)]
        public string? PaymentMethod { get; set; }

        // Starea platii.
        [MaxLength(30)]
        public string? PaymentStatus { get; set; }

        // Codul promotional aplicat.
        [MaxLength(50)]
        public string? PromoCode { get; set; }

        // Subtotalul produselor, inainte de reducere.
        [Column(TypeName = "decimal(18,2)")]
        public decimal SubtotalAmount { get; set; }

        // Valoarea reducerii acordate.
        [Column(TypeName = "decimal(18,2)")]
        public decimal DiscountAmount { get; set; }

        // Produsele comandate.
        public ICollection<OrderItem> OrderItems { get; set; }
            = new List<OrderItem>();
    }
}
