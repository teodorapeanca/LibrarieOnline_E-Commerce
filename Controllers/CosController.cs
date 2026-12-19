using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using LibrarieOnline.Data;
using LibrarieOnline.Models;
using LibrarieOnline.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibrarieOnline.Controllers
{
    [Authorize(Roles = "User")]
    public class CosController : Controller
    {
        private readonly IBookService _bookService;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly BookRatingService _bookRatingService;
        private readonly DiscountService _discountService;

        public CosController(
            IBookService bookService,
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            BookRatingService bookRatingService,
            DiscountService discountService)
        {
            _bookService = bookService;
            _context = context;
            _userManager = userManager;
            _bookRatingService = bookRatingService;
            _discountService = discountService;
        }

        private string GetUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new InvalidOperationException(
                    "Utilizatorul nu este autentificat.");
        }

        public async Task<IActionResult> Index()
        {
            var userId = GetUserId();

            var cart = await _context.CartItems
                .Where(c => c.UserId == userId)
                .ToListAsync();

            var cartItems = new List<CartItemViewModel>();

            foreach (var item in cart)
            {
                var book = await _bookService.GetBookById(item.BookId);

                if (book != null)
                {
                    cartItems.Add(new CartItemViewModel
                    {
                        Book = book,
                        Quantity = item.Quantity
                    });
                }
            }

            // Informatii pentru confirmarea vocala.

            ViewBag.AudioAddedBookId =
                TempData["AudioAddedBookId"];

            ViewBag.AudioAddedBookTitle =
                TempData["AudioAddedBookTitle"];

            ViewBag.AudioAddedBookQuantity =
                TempData["AudioAddedBookQuantity"];

            ViewBag.AudioAddedBookIsPreorder =
                TempData["AudioAddedBookIsPreorder"];

            return View(cartItems);
        }

        public async Task<IActionResult> AddToCart(int id)
        {
            var userId = GetUserId();

            var book = await _bookService.GetBookById(id);

            if (book == null)
                return NotFound();

            var cartItem = await _context.CartItems
                .FirstOrDefaultAsync(c =>
                    c.UserId == userId && c.BookId == id);

            if (cartItem == null)
            {
                cartItem = new CartItem
                {
                    UserId = userId,
                    BookId = id,
                    Quantity = 1
                };

                _context.CartItems.Add(cartItem);
            }
            else
            {
                cartItem.Quantity++;
            }

            await _context.SaveChangesAsync();

            // Confirmarea audio este pregatita numai
            // dupa salvarea cu succes in baza de date.

            TempData["AudioAddedBookId"] = book.BookId;

            TempData["AudioAddedBookTitle"] = book.Title;

            TempData["AudioAddedBookQuantity"] =
                cartItem.Quantity;

            TempData["AudioAddedBookIsPreorder"] =
                cartItem.Quantity > Math.Max(0, book.Stock);

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> RemoveFromCart(int id)
        {
            var userId = GetUserId();

            var cartItem = await _context.CartItems
                .FirstOrDefaultAsync(c =>
                    c.UserId == userId && c.BookId == id);

            if (cartItem != null)
            {
                if (cartItem.Quantity > 1)
                    cartItem.Quantity--;
                else
                    _context.CartItems.Remove(cartItem);

                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Clear()
        {
            var userId = GetUserId();

            var cartItems = await _context.CartItems
                .Where(c => c.UserId == userId)
                .ToListAsync();

            _context.CartItems.RemoveRange(cartItems);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            var userId = GetUserId();

            var cartItems = await _context.CartItems
                .Where(c => c.UserId == userId)
                .ToListAsync();

            if (!cartItems.Any())
            {
                TempData["Message"] = "Coșul este gol.";
                return RedirectToAction(nameof(Index));
            }

            decimal subtotal = 0;

            foreach (var item in cartItems)
            {
                var book = await _context.Books
                    .FirstOrDefaultAsync(b => b.BookId == item.BookId);

                if (book == null || item.Quantity <= 0)
                {
                    TempData["Message"] =
                        "Coșul conține produse indisponibile sau cantități invalide.";

                    return RedirectToAction(nameof(Index));
                }

                subtotal += book.Price * item.Quantity;
            }

            var model = new CheckoutViewModel();

            var customer = await _userManager.FindByIdAsync(userId);

            await PopulateDiscountsAsync(
                model,
                subtotal,
                cartItems.Sum(c => c.Quantity),
                customer?.Email);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FinalizeazaComanda(
            CheckoutViewModel model)
        {
            model.DeliveryMethod = model.DeliveryMethod?.Trim() ?? "";
            model.DeliveryAddress = model.DeliveryAddress?.Trim() ?? "";
            model.PaymentMethod = model.PaymentMethod?.Trim() ?? "";
            model.PromoCode = model.PromoCode?.Trim();

            if (model.DeliveryMethod != "Domiciliu" &&
                model.DeliveryMethod != "Easybox")
            {
                ModelState.AddModelError(
                    nameof(model.DeliveryMethod),
                    "Selectează o modalitate de livrare validă.");
            }

            if (model.PaymentMethod != "Ramburs" &&
                model.PaymentMethod != "Card")
            {
                ModelState.AddModelError(
                    nameof(model.PaymentMethod),
                    "Selectează o modalitate de plată validă.");
            }

            if (string.IsNullOrWhiteSpace(model.DeliveryAddress))
            {
                ModelState.AddModelError(
                    nameof(model.DeliveryAddress),
                    "Introdu adresa de livrare sau locația easybox-ului.");
            }

            if (!ModelState.IsValid)
            {
                await RecalculateCheckoutTotals(model);
                return View("Checkout", model);
            }

            var userId = GetUserId();

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable);

            var cartItems = await _context.CartItems
                .Where(c => c.UserId == userId)
                .ToListAsync();

            if (!cartItems.Any())
            {
                TempData["Message"] = "Coșul este gol.";
                return RedirectToAction(nameof(Index));
            }

            var order = new Order
            {
                UserId = userId,
                OrderDate = DateTime.UtcNow,
                DeliveryMethod = model.DeliveryMethod,
                DeliveryAddress = model.DeliveryAddress,
                PaymentMethod = model.PaymentMethod,
                PaymentStatus = "Neplătită",
                OrderItems = new List<OrderItem>()
            };

            var admins = await _userManager.GetUsersInRoleAsync("Admin");

            var customer = await _userManager.FindByIdAsync(userId);

            var customerName =
                customer?.Email ?? "Utilizator necunoscut";

            // Verificam reducerile inainte de orice modificare a stocului.

            decimal subtotal = 0;

            foreach (var cartItem in cartItems)
            {
                var book = await _context.Books.FindAsync(cartItem.BookId);

                if (book == null || cartItem.Quantity <= 0)
                {
                    TempData["Message"] =
                        "Coșul conține produse indisponibile.";

                    return RedirectToAction(nameof(Index));
                }

                subtotal += book.Price * cartItem.Quantity;
            }

            await PopulateDiscountsAsync(
                model,
                subtotal,
                cartItems.Sum(c => c.Quantity),
                customer?.Email);

            if (!string.IsNullOrWhiteSpace(model.PromoCode) &&
                !model.AvailableOffers.Any(o =>
                    o.MeetsCartConditions &&
                    o.PromoCodes.Contains(
                        model.PromoCode,
                        StringComparer.OrdinalIgnoreCase)))
            {
                ModelState.AddModelError(
                    nameof(model.PromoCode),
                    "Codul promoțional nu este valid pentru această comandă.");

                return View("Checkout", model);
            }
            foreach (var cartItem in cartItems)
            {
                var book = await _context.Books
                    .FirstOrDefaultAsync(
                        b => b.BookId == cartItem.BookId);

                if (book == null || cartItem.Quantity <= 0)
                {
                    TempData["Message"] =
                        "Una dintre cărțile din coș nu mai este disponibilă.";

                    return RedirectToAction(nameof(Index));
                }

                int oldStock = book.Stock;
                int availableStock = Math.Max(0, oldStock);

                int pendingQuantity = Math.Max(
                    0,
                    cartItem.Quantity - availableStock);

                order.OrderItems.Add(new OrderItem
                {
                    BookId = book.BookId,
                    Quantity = cartItem.Quantity,
                    UnitPrice = book.Price,
                    IsPreorder = pendingQuantity > 0,
                    PendingQuantity = pendingQuantity
                });

                book.Stock = checked(book.Stock - cartItem.Quantity);

                // Inchidem alarmele vechi cand starea se schimba.

                if (book.Stock != 0 || oldStock != 0)
                {
                    var previousAlerts = await _context.Notifications
                        .Where(n => n.BookId == book.BookId &&
                            !n.IsResolved &&
                            n.Message.StartsWith("Alarmă stoc:"))
                        .ToListAsync();

                    foreach (var notification in previousAlerts)
                        notification.IsResolved = true;
                }

                // TIP 1: Alarma de stoc, exclusiv la zero.

                if (oldStock > 0 && book.Stock == 0)
                {
                    foreach (var admin in admins)
                    {
                        _context.Notifications.Add(new Notification
                        {
                            UserId = admin.Id,
                            Order = order,
                            BookId = book.BookId,
                            Message =
                                $"Alarmă stoc: Cartea „{book.Title}” " +
                                "a ajuns la stoc 0.",
                            CreatedAt = DateTime.UtcNow,
                            IsRead = false
                        });
                    }
                }

                // TIP 2: Notificare de precomanda.

                if (pendingQuantity > 0)
                {
                    foreach (var admin in admins)
                    {
                        _context.Notifications.Add(new Notification
                        {
                            UserId = admin.Id,
                            Order = order,
                            BookId = book.BookId,
                            Message =
                                $"Clientul {customerName} a comandat " +
                                $"{pendingQuantity} " +
                                (pendingQuantity == 1
                                    ? "exemplar"
                                    : "exemplare") +
                                $" din cartea „{book.Title}” " +
                                "pe precomandă.",
                            CreatedAt = DateTime.UtcNow,
                            IsRead = false
                        });
                    }
                }
            }

            // Salvam reducerea calculata de serviciul de reduceri.

            var appliedOffer = model.AvailableOffers.FirstOrDefault(
                o => o.DiscountId == model.AppliedDiscountId);

            order.PromoCode = appliedOffer?.RequiresPromoCode == true
                ? model.PromoCode?.ToUpperInvariant()
                : null;

            order.SubtotalAmount = model.SubtotalAmount;
            order.DiscountAmount = model.DiscountAmount;
            order.TotalAmount = model.TotalAmount;

            order.PaymentStatus = model.PaymentMethod == "Card"
                ? "Simulată"
                : "La livrare";

            // Solicitari de evaluare pentru cartile acoperite din stoc.

            foreach (var item in order.OrderItems)
            {
                if (item.Quantity > item.PendingQuantity)
                {
                    await _bookRatingService.CreateRatingRequestAsync(
                        userId, item.BookId);
                }
            }

            _context.Orders.Add(order);
            _context.CartItems.RemoveRange(cartItems);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            bool hasPreorders = order.OrderItems
                .Any(item => item.IsPreorder);

            TempData["Message"] = hasPreorders
                ? "Comanda a fost înregistrată cu succes! " +
                  "Produsele aflate în precomandă vor fi " +
                  "procesate după reaprovizionare."
                : "Comanda a fost finalizată cu succes!";

            return RedirectToAction(nameof(Index));
        }
        private async Task RecalculateCheckoutTotals(
    CheckoutViewModel model)
        {
            var userId = GetUserId();

            var cartItems = await _context.CartItems
                .Where(c => c.UserId == userId)
                .ToListAsync();

            decimal subtotal = 0;

            foreach (var item in cartItems)
            {
                var book = await _context.Books
                    .FirstOrDefaultAsync(b => b.BookId == item.BookId);

                if (book != null && item.Quantity > 0)
                {
                    subtotal += book.Price * item.Quantity;
                }
            }

            var customer = await _userManager.FindByIdAsync(userId);

            await PopulateDiscountsAsync(
                model,
                subtotal,
                cartItems.Sum(c => c.Quantity),
                customer?.Email);
        }

        // Obtinem ofertele disponibile si calculam reducerea.

        private async Task PopulateDiscountsAsync(
            CheckoutViewModel model,
            decimal subtotal,
            int quantity,
            string? email)
        {
            var bestOffer =
                await _discountService.GetBestAvailableOfferAsync(
                    subtotal,
                    quantity,
                    email);

            var offers = new List<Discount>();

            if (bestOffer != null)
            {
                offers.Add(bestOffer);
            }

            model.TotalBookQuantity = quantity;

            model.AvailableOffers = offers.Select(d =>
            {
                var codes = (d.PromoCodes ?? "").Split(
                    new[] { ',', ';', '\r', '\n', ' ', '\t' },
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries);

                return new CheckoutDiscountOffer
                {
                    DiscountId = d.DiscountId,

                    Title = d.Title,

                    Percentage = d.Percentage,

                    MinimumOrderAmount = d.MinimumOrderAmount,

                    MinimumBookQuantity = d.MinimumBookQuantity,

                    PromoCodes = codes,

                    RequiresPromoCode = codes.Length > 0,

                    MeetsCartConditions =
                        _discountService.IsDiscountEligible(
                            d,
                            subtotal,
                            quantity,
                            email,
                            codes.FirstOrDefault()),

                    PotentialDiscountAmount = Math.Round(
                        subtotal * d.Percentage / 100m,
                        2,
                        MidpointRounding.AwayFromZero)
                };

            }).ToList();

            var result =
                await _discountService.CalculateBestDiscountAsync(
                    subtotal,
                    quantity,
                    email,
                    model.PromoCode);

            model.SubtotalAmount = result.Subtotal;

            model.DiscountAmount = result.DiscountAmount;

            model.TotalAmount = result.TotalAmount;

            model.AppliedDiscountId = result.DiscountId;

            model.AppliedDiscountTitle = result.DiscountTitle;

            model.AppliedDiscountPercentage = result.Percentage;
        }

        // Previzualizarea reducerii fara plasarea comenzii.

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PreviewDiscount(
            string? promoCode)
        {
            var model = new CheckoutViewModel
            {
                PromoCode = promoCode?.Trim()
            };

            await RecalculateCheckoutTotals(model);

            bool validCode =
                string.IsNullOrWhiteSpace(model.PromoCode) ||
                model.AvailableOffers.Any(o =>
                    o.MeetsCartConditions &&
                    o.PromoCodes.Contains(
                        model.PromoCode,
                        StringComparer.OrdinalIgnoreCase));

            return Json(new
            {
                subtotal = model.SubtotalAmount,

                discount = model.DiscountAmount,

                total = model.TotalAmount,

                title = model.AppliedDiscountTitle,

                percentage = model.AppliedDiscountPercentage,

                validCode
            });
        }
    }
}