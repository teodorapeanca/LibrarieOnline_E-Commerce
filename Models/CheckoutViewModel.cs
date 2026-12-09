using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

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

        [BindNever]
        public decimal SubtotalAmount { get; set; }

        [BindNever]
        public decimal DiscountAmount { get; set; }

        [BindNever]
        public decimal TotalAmount { get; set; }

        // Numarul total de exemplare din cos.
        [BindNever]
        public int TotalBookQuantity { get; set; }

        // Ofertele disponibile pentru utilizatorul autentificat.
        [BindNever]
        public List<CheckoutDiscountOffer> AvailableOffers { get; set; }
            = new List<CheckoutDiscountOffer>();

        // Informatii despre reducerea aplicata.
        [BindNever]
        public int? AppliedDiscountId { get; set; }

        [BindNever]
        public string? AppliedDiscountTitle { get; set; }

        [BindNever]
        public decimal AppliedDiscountPercentage { get; set; }
    }

    // Informatiile despre oferte care pot fi afisate clientului.
    public class CheckoutDiscountOffer
    {
        public int DiscountId { get; set; }

        public string Title { get; set; } = string.Empty;

        public decimal Percentage { get; set; }

        public decimal? MinimumOrderAmount { get; set; }

        public int? MinimumBookQuantity { get; set; }

        public string[] PromoCodes { get; set; }
            = System.Array.Empty<string>();

        public bool MeetsCartConditions { get; set; }

        public bool RequiresPromoCode { get; set; }

        public decimal PotentialDiscountAmount { get; set; }
    }
}