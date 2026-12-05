using LibrarieOnline.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace LibrarieOnline.Controllers
{
    [Authorize(Roles = "User")]
    public class BookRatingsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public BookRatingsController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        private string GetUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new InvalidOperationException(
                    "Utilizatorul nu este autentificat.");
        }

        // Afisarea tuturor solicitarilor restante.
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = GetUserId();

            var requests = await _context.BookRatings
                .AsNoTracking()
                .Include(r => r.Book)
                .Where(r =>
                    r.UserId == userId &&
                    r.Rating == null &&
                    !r.IsDismissed)
                .OrderByDescending(r => r.CreatedAt)
                .ThenByDescending(r => r.BookRatingId)
                .ToListAsync();

            return View(requests);
        }

        // Acordarea unei note de la 1 la 5 stele.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Rate(
            int id, int rating, bool fromHome = false)
        {
            if (rating < 1 || rating > 5)
                return BadRequest("Evaluarea trebuie sa fie intre 1 si 5.");

            var userId = GetUserId();

            var request = await _context.BookRatings
                .FirstOrDefaultAsync(r =>
                    r.BookRatingId == id &&
                    r.UserId == userId &&
                    r.Rating == null &&
                    !r.IsDismissed);

            if (request == null)
                return NotFound();

            // Verificam daca utilizatorul a cumparat
            // cel putin un exemplar din carte.
            bool eligible = await _context.OrderItems
                .AnyAsync(item =>
                    item.BookId == request.BookId &&
                    item.Order != null &&
                    item.Order.UserId == userId &&
                    item.Quantity > item.PendingQuantity);

            if (!eligible)
                return Forbid();

            request.Rating = rating;
            request.RatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            if (fromHome)
                return RedirectToAction("Index", "Home");

            return RedirectToAction(nameof(Index));
        }

        // Eliminarea solicitarii prin apasarea butonului X.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Dismiss(
            int id, bool fromHome = false)
        {
            var userId = GetUserId();

            var request = await _context.BookRatings
                .FirstOrDefaultAsync(r =>
                    r.BookRatingId == id &&
                    r.UserId == userId &&
                    r.Rating == null &&
                    !r.IsDismissed);

            if (request == null)
                return NotFound();

            request.IsDismissed = true;

            await _context.SaveChangesAsync();

            if (fromHome)
                return RedirectToAction("Index", "Home");

            return RedirectToAction(nameof(Index));
        }
    }
}