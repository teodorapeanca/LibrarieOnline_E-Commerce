using System;
using System.ComponentModel.DataAnnotations;

namespace LibrarieOnline.Models
{
    public class Discount
    {
        public int DiscountId { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Range(0.01, 100)]
        public decimal Percentage { get; set; }

        [Range(0.01, double.MaxValue)]
        public decimal? MinimumOrderAmount { get; set; }

        [Range(1, int.MaxValue)]
        public int? MinimumBookQuantity { get; set; }

        public string? EligibleUserEmails { get; set; }

        public string? PromoCodes { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}