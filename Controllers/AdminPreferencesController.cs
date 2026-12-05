using LibrarieOnline.Data;
using LibrarieOnline.Models;
using LibrarieOnline.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibrarieOnline.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminPreferencesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly OllamaService _ollamaService;
        private readonly ILogger<AdminPreferencesController> _logger;

        public AdminPreferencesController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            OllamaService ollamaService,
            ILogger<AdminPreferencesController> logger)
        {
            _context = context;
            _userManager = userManager;
            _ollamaService = ollamaService;
            _logger = logger;
        }

        // Lista utilizatorilor cu rolul User.
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var users = await _userManager
                .GetUsersInRoleAsync("User");

            var ratingCounts = await _context.BookRatings
                .AsNoTracking()
                .Where(r => r.Rating != null && !r.IsDismissed)
                .GroupBy(r => r.UserId)
                .Select(g => new
                {
                    UserId = g.Key,
                    Count = g.Count()
                })
                .ToDictionaryAsync(
                    x => x.UserId,
                    x => x.Count);

            ViewBag.RatingCounts = ratingCounts;

            return View(users
                .OrderBy(u => u.Email)
                .ToList());
        }

        // Profilul individual al utilizatorului.
        [HttpGet]
        public async Task<IActionResult> Details(
            string id,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
                return NotFound();

            if (!await _userManager.IsInRoleAsync(user, "User"))
                return NotFound();

            var ratings = await _context.BookRatings
                .AsNoTracking()
                .Include(r => r.Book)
                    .ThenInclude(b => b!.Author)
                .Include(r => r.Book)
                    .ThenInclude(b => b!.Category)
                .Where(r =>
                    r.UserId == id &&
                    r.Rating != null &&
                    !r.IsDismissed)
                .OrderByDescending(r => r.RatedAt)
                .ThenByDescending(r => r.BookRatingId)
                .ToListAsync(cancellationToken);

            ViewBag.SelectedUser = user;
            ViewBag.AiProfile = null;
            ViewBag.AiProfileError = null;

            // Generam profilul AI numai daca exista evaluari.
            if (ratings.Any())
            {
                try
                {
                    ViewBag.AiProfile =
                        await _ollamaService
                            .GenerateReaderProfileAsync(
                                ratings,
                                cancellationToken);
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
                        "Eroare la generarea profilului AI.");

                    ViewBag.AiProfileError =
                        "Profilul inteligent nu a putut fi generat momentan. " +
                        "Evaluările utilizatorului rămân disponibile.";
                }
            }

            return View(ratings);
        }
    }
}