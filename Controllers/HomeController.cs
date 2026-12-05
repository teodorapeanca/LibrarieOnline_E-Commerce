using LibrarieOnline.Data;
using LibrarieOnline.Models;
using LibrarieOnline.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Security.Claims;

namespace LibrarieOnline.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IBookService _bookService;
        private readonly ApplicationDbContext _context;
        private readonly PersonalizedRecommendationService
            _recommendationService;

        public HomeController(
            ILogger<HomeController> logger,
            IBookService bookService,
            ApplicationDbContext context,
            PersonalizedRecommendationService recommendationService)
        {
            _logger = logger;
            _bookService = bookService;
            _context = context;
            _recommendationService = recommendationService;
        }

        public async Task<IActionResult> Index()
        {
            var books = await _bookService.GetAllBooks();

            ViewBag.RatingRequests = new List<BookRating>();
            ViewBag.TotalRatingRequests = 0;

            // Solicitarile de evaluare sunt disponibile
            // exclusiv utilizatorilor cu rolul User.
            if (User.Identity?.IsAuthenticated == true &&
                User.IsInRole("User"))
            {
                var userId = User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

                if (!string.IsNullOrWhiteSpace(userId))
                {
                    var pendingRequests = _context.BookRatings
                        .AsNoTracking()
                        .Where(r =>
                            r.UserId == userId &&
                            r.Rating == null &&
                            !r.IsDismissed);

                    // Numarul total de solicitari restante.
                    ViewBag.TotalRatingRequests =
                        await pendingRequests.CountAsync();

                    // Afisam maximum trei solicitari,
                    // incepand cu cele mai recente.
                    ViewBag.RatingRequests =
                        await pendingRequests
                            .Include(r => r.Book)
                            .OrderByDescending(r => r.CreatedAt)
                            .ThenByDescending(r => r.BookRatingId)
                            .Take(3)
                            .ToListAsync();
                }
            }

            return View(books);
        }

        // Recomandari personalizate bazate pe modelul AI E5.
        [Authorize(Roles = "User")]
        [HttpGet]
        public async Task<IActionResult> Recomandari(
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Challenge();

            ViewBag.RecommendationError = null;
            ViewBag.HasPositiveRatings = false;

            var recommendations = new List<Book>();

            try
            {
                // Verificam daca utilizatorul a acordat
                // cel putin o nota de 4 sau 5.
                bool hasPositiveRatings =
                    await _context.BookRatings
                        .AsNoTracking()
                        .AnyAsync(r =>
                            r.UserId == userId &&
                            !r.IsDismissed &&
                            (r.Rating == 4 || r.Rating == 5),
                            cancellationToken);

                ViewBag.HasPositiveRatings = hasPositiveRatings;

                // Apelam modelul AI numai daca exista
                // cel putin o evaluare pozitiva.
                if (hasPositiveRatings)
                {
                    recommendations =
                        await _recommendationService
                            .GetRecommendationsAsync(
                                userId,
                                cancellationToken);
                }
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Eroare la generarea recomandarilor personalizate.");

                ViewBag.RecommendationError =
                    "Recomandările personalizate nu au putut fi " +
                    "generate momentan. Te rugăm să încerci din nou.";
            }

            return View(recommendations);
        }

        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id
                    ?? HttpContext.TraceIdentifier
            });
        }
    }
}