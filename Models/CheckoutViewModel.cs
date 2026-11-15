
using System.ComponentModel.DataAnnotations;

namespace LibrarieOnline.Models
{
    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Selectează modalitatea de livrare.")]
        public string DeliveryMethod { get; set; } = "Domiciliu";

        [Required(ErrorMessage = "Introdu adresa de livrare sau locația easybox-ului.")]
        [StringLength(500, ErrorMessage = "Adresa nu poate depăși 500 de caractere.")]
        public string DeliveryAddress { get; set; } = string.Empty;

        [Required(ErrorMessage = "Selectează modalitatea de plată.")]
        public string PaymentMethod { get; set; } = "Ramburs";

        public string? PromoCode { get; set; }

        public decimal SubtotalAmount { get; set; }

        public decimal DiscountAmount { get; set; }

        public decimal TotalAmount { get; set; }
    }
}
