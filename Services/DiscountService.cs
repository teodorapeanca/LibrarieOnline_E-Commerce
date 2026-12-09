using LibrarieOnline.Data;
using LibrarieOnline.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LibrarieOnline.Services
{
    public class DiscountService
    {
        private readonly ApplicationDbContext _context;

        public DiscountService(ApplicationDbContext context)
        {
            _context = context;
        }

        // Obtinem toate reducerile configurate de administrator.
        public async Task<List<Discount>> GetAllDiscountsAsync()
        {
            return await _context.Discounts
                .AsNoTracking()
                .OrderByDescending(d => d.CreatedAt)
                .ToListAsync();
        }

        // Obtinem reducerile active.
        public async Task<List<Discount>> GetActiveDiscountsAsync()
        {
            return await _context.Discounts
                .AsNoTracking()
                .Where(d => d.IsActive)
                .OrderByDescending(d => d.Percentage)
                .ThenBy(d => d.DiscountId)
                .ToListAsync();
        }

        // Separarea adreselor de email si a codurilor promotionale.
        private static string[] SplitValues(string? values)
        {
            if (string.IsNullOrWhiteSpace(values))
            {
                return Array.Empty<string>();
            }

            return values.Split(
                new[] { ',', ';', '\r', '\n', ' ', '\t' },
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries);
        }

        // Verificam daca utilizatorul este eligibil.
        public bool IsUserEligible(
            Discount discount,
            string? userEmail)
        {
            var eligibleEmails =
                SplitValues(discount.EligibleUserEmails);

            if (eligibleEmails.Length == 0)
            {
                return true;
            }

            if (string.IsNullOrWhiteSpace(userEmail))
            {
                return false;
            }

            return eligibleEmails.Contains(
                userEmail.Trim(),
                StringComparer.OrdinalIgnoreCase);
        }

        // Verificam toate conditiile completate de administrator.
        public bool IsDiscountEligible(
            Discount discount,
            decimal subtotal,
            int totalBookQuantity,
            string? userEmail,
            string? promoCode)
        {
            if (!discount.IsActive)
            {
                return false;
            }

            if (discount.Percentage <= 0 ||
                discount.Percentage > 100)
            {
                return false;
            }

            if (subtotal <= 0 || totalBookQuantity <= 0)
            {
                return false;
            }

            // Valoarea minima a comenzii.
            if (discount.MinimumOrderAmount.HasValue &&
                subtotal < discount.MinimumOrderAmount.Value)
            {
                return false;
            }

            // Numarul minim de exemplare.
            if (discount.MinimumBookQuantity.HasValue &&
                totalBookQuantity < discount.MinimumBookQuantity.Value)
            {
                return false;
            }

            // Utilizatorii eligibili.
            if (!IsUserEligible(discount, userEmail))
            {
                return false;
            }

            // Codurile promotionale.
            var acceptedCodes = SplitValues(discount.PromoCodes);

            if (acceptedCodes.Length > 0)
            {
                if (string.IsNullOrWhiteSpace(promoCode))
                {
                    return false;
                }

                if (!acceptedCodes.Contains(
                    promoCode.Trim(),
                    StringComparer.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            return true;
        }

        // Obtinem ofertele care se adreseaza utilizatorului.
        public async Task<List<Discount>> GetAvailableOffersAsync(
            string? userEmail)
        {
            var discounts = await GetActiveDiscountsAsync();

            return discounts
                .Where(d => IsUserEligible(d, userEmail))
                .ToList();
        }
        // Selectam oferta cea mai avantajoasa,
        // indiferent daca utilizatorul a introdus codul.
        public async Task<Discount?> GetBestAvailableOfferAsync(
            decimal subtotal,
            int totalBookQuantity,
            string? userEmail)
        {
            var discounts =
                await GetAvailableOffersAsync(userEmail);

            return discounts
                .Where(d => IsDiscountEligible(
                    d,
                    subtotal,
                    totalBookQuantity,
                    userEmail,
                    SplitValues(d.PromoCodes).FirstOrDefault()))
                .OrderByDescending(d => d.Percentage)
                .ThenBy(d => SplitValues(d.PromoCodes).Length > 0)
                .ThenBy(d => d.DiscountId)
                .FirstOrDefault();
        }

        // Selectam cea mai avantajoasa reducere eligibila.
        public async Task<DiscountResult> CalculateBestDiscountAsync(
    decimal subtotal,
    int totalBookQuantity,
    string? userEmail,
    string? promoCode)
        {
            var bestDiscount =
                await GetBestAvailableOfferAsync(
                    subtotal,
                    totalBookQuantity,
                    userEmail);

            if (bestDiscount == null ||
                !IsDiscountEligible(
                    bestDiscount,
                    subtotal,
                    totalBookQuantity,
                    userEmail,
                    promoCode))
            {
                return new DiscountResult
                {
                    Subtotal = subtotal,
                    DiscountAmount = 0,
                    TotalAmount = subtotal,
                    Percentage = 0
                };
            }

            decimal discountAmount = Math.Round(
                subtotal * bestDiscount.Percentage / 100m,
                2,
                MidpointRounding.AwayFromZero);

            return new DiscountResult
            {
                DiscountId = bestDiscount.DiscountId,
                DiscountTitle = bestDiscount.Title,
                Percentage = bestDiscount.Percentage,
                Subtotal = subtotal,
                DiscountAmount = discountAmount,
                TotalAmount = subtotal - discountAmount
            };
        }
    }

    // Rezultatul calculului reducerii.
    public class DiscountResult
    {
        public int? DiscountId { get; set; }

        public string? DiscountTitle { get; set; }

        public decimal Percentage { get; set; }

        public decimal Subtotal { get; set; }

        public decimal DiscountAmount { get; set; }

        public decimal TotalAmount { get; set; }

        public bool HasDiscount => DiscountId.HasValue;
    }
}