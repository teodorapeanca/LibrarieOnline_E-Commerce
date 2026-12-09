using LibrarieOnline.Data;
using LibrarieOnline.Models;
using LibrarieOnline.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;

namespace LibrarieOnline.Controllers
{
    [Authorize(Roles = "Admin")]
    public class DiscountsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly DiscountService _discountService;
        private readonly UserManager<ApplicationUser> _userManager;

        public DiscountsController(
            ApplicationDbContext context,
            DiscountService discountService,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _discountService = discountService;
            _userManager = userManager;
        }

        // Obtinem adresele de email ale conturilor User.
        private async Task<string[]> GetUserEmailsAsync()
        {
            var users =
                await _userManager.GetUsersInRoleAsync("User");

            return users
                .Where(u => !string.IsNullOrWhiteSpace(u.Email))
                .Select(u => u.Email!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(email => email)
                .ToArray();
        }

        // Afisarea tuturor reducerilor si utilizatorilor.
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var discounts =
                await _discountService.GetAllDiscountsAsync();

            ViewBag.UserEmails = await GetUserEmailsAsync();

            return View(discounts);
        }

        // Crearea si activarea unei reduceri noi.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Title,Percentage,MinimumOrderAmount," +
                  "MinimumBookQuantity,EligibleUserEmails,PromoCodes")]
            Discount discount)
        {
            NormalizeDiscount(discount);
            ValidateDiscount(discount);

            await ValidateSelectedUsersAsync(discount);

            if (!ModelState.IsValid)
            {
                return RedirectWithValidationErrors();
            }

            discount.IsActive = true;
            discount.CreatedAt = DateTime.UtcNow;

            _context.Discounts.Add(discount);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Reducerea a fost adaugata si activata cu succes.";

            return RedirectToAction(nameof(Index));
        }

        // Modificarea unei reduceri existente.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Title,Percentage,MinimumOrderAmount," +
                  "MinimumBookQuantity,EligibleUserEmails,PromoCodes")]
            Discount updatedDiscount)
        {
            var discount =
                await _context.Discounts.FindAsync(id);

            if (discount == null)
            {
                return NotFound();
            }

            NormalizeDiscount(updatedDiscount);
            ValidateDiscount(updatedDiscount);

            await ValidateSelectedUsersAsync(updatedDiscount);

            if (!ModelState.IsValid)
            {
                return RedirectWithValidationErrors();
            }

            discount.Title = updatedDiscount.Title;
            discount.Percentage = updatedDiscount.Percentage;

            discount.MinimumOrderAmount =
                updatedDiscount.MinimumOrderAmount;

            discount.MinimumBookQuantity =
                updatedDiscount.MinimumBookQuantity;

            discount.EligibleUserEmails =
                updatedDiscount.EligibleUserEmails;

            discount.PromoCodes =
                updatedDiscount.PromoCodes;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Reducerea a fost modificata cu succes.";

            return RedirectToAction(nameof(Index));
        }
        // Activarea sau dezactivarea unei reduceri.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var discount =
                await _context.Discounts.FindAsync(id);

            if (discount == null)
            {
                return NotFound();
            }

            discount.IsActive = !discount.IsActive;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                discount.IsActive
                    ? "Reducerea a fost activata."
                    : "Reducerea a fost dezactivata.";

            return RedirectToAction(nameof(Index));
        }

        // Stergerea unei reduceri.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var discount =
                await _context.Discounts.FindAsync(id);

            if (discount == null)
            {
                return NotFound();
            }

            _context.Discounts.Remove(discount);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Reducerea a fost stearsa cu succes.";

            return RedirectToAction(nameof(Index));
        }

        // Separarea adreselor de email si a codurilor.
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

        // Normalizarea campurilor introduse de administrator.
        private static void NormalizeDiscount(Discount discount)
        {
            discount.Title =
                discount.Title?.Trim() ?? string.Empty;

            var emails = SplitValues(discount.EligibleUserEmails)
                .Select(email => email.ToLowerInvariant())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var codes = SplitValues(discount.PromoCodes)
                .Select(code => code.ToUpperInvariant())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            discount.EligibleUserEmails =
                emails.Length > 0
                    ? string.Join(", ", emails)
                    : null;

            discount.PromoCodes =
                codes.Length > 0
                    ? string.Join(", ", codes)
                    : null;
        }

        // Verificam daca utilizatorii selectati exista
        // si au rolul User.
        private async Task ValidateSelectedUsersAsync(
            Discount discount)
        {
            var selectedEmails =
                SplitValues(discount.EligibleUserEmails);

            // Daca nu este selectat nimeni,
            // reducerea este destinata tuturor.
            if (selectedEmails.Length == 0)
            {
                return;
            }

            var validEmails = await GetUserEmailsAsync();

            foreach (var email in selectedEmails)
            {
                if (!validEmails.Contains(
                    email,
                    StringComparer.OrdinalIgnoreCase))
                {
                    ModelState.AddModelError(
                        nameof(Discount.EligibleUserEmails),
                        "Utilizatorul nu este eligibil: " + email);
                }
            }
        }
        // Verificarea datelor introduse.
        private void ValidateDiscount(Discount discount)
        {
            // Valoarea minima si numarul minim de carti
            // nu pot fi completate simultan.
            if (discount.MinimumOrderAmount.HasValue &&
                discount.MinimumBookQuantity.HasValue)
            {
                ModelState.AddModelError(
                    nameof(Discount.MinimumOrderAmount),
                    "Alege o singură condiție: valoarea minimă " +
                    "a comenzii sau numărul minim de cărți.");
            }

            if (string.IsNullOrWhiteSpace(discount.Title))
            {
                ModelState.AddModelError(
                    nameof(Discount.Title),
                    "Introdu titlul reducerii.");
            }

            if (discount.Percentage < 0.01m ||
                discount.Percentage > 100m)
            {
                ModelState.AddModelError(
                    nameof(Discount.Percentage),
                    "Procentul trebuie sa fie intre 0,01 si 100.");
            }

            if (decimal.Round(discount.Percentage, 2)
                != discount.Percentage)
            {
                ModelState.AddModelError(
                    nameof(Discount.Percentage),
                    "Procentul poate avea maximum doua zecimale.");
            }

            if (discount.MinimumOrderAmount.HasValue)
            {
                decimal amount =
                    discount.MinimumOrderAmount.Value;

                if (amount <= 0 ||
                    amount > 9999999999999999.99m ||
                    decimal.Round(amount, 2) != amount)
                {
                    ModelState.AddModelError(
                        nameof(Discount.MinimumOrderAmount),
                        "Introdu o valoare minima valida, " +
                        "cu maximum doua zecimale.");
                }
            }

            if (discount.MinimumBookQuantity.HasValue &&
                discount.MinimumBookQuantity.Value <= 0)
            {
                ModelState.AddModelError(
                    nameof(Discount.MinimumBookQuantity),
                    "Numarul minim de carti trebuie sa fie pozitiv.");
            }

            var emailValidator = new EmailAddressAttribute();

            foreach (var email in
                SplitValues(discount.EligibleUserEmails))
            {
                if (!emailValidator.IsValid(email))
                {
                    ModelState.AddModelError(
                        nameof(Discount.EligibleUserEmails),
                        "Adresa de email invalida: " + email);
                }
            }
        }

        // Afisarea erorilor de validare.
        private IActionResult RedirectWithValidationErrors()
        {
            var errors = ModelState.Values
                .SelectMany(value => value.Errors)
                .Select(error =>
                    string.IsNullOrWhiteSpace(error.ErrorMessage)
                        ? "Una dintre valorile introduse este invalida."
                        : error.ErrorMessage)
                .Distinct()
                .ToList();

            TempData["ErrorMessage"] =
                string.Join(" ", errors);

            return RedirectToAction(nameof(Index));
        }
    }
}