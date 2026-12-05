
using LibrarieOnline.Data;
using LibrarieOnline.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace LibrarieOnline.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminBookRatingsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IBookService _bookService;
        private readonly BookPopularityService _bookPopularityService;

        public AdminBookRatingsController(
            ApplicationDbContext context,
            IBookService bookService,
            BookPopularityService bookPopularityService)
        {
            _context = context;
            _bookService = bookService;
            _bookPopularityService = bookPopularityService;
        }

        // Afiseaza toate cartile, inclusiv cele neevaluate.
        public async Task<IActionResult> Index()
        {
            var books = (await _bookService.GetAllBooks())
                .OrderBy(b => b.Title)
                .ThenBy(b => b.BookId)
                .ToList();

            var statistics =
                await _bookPopularityService.GetAllStatisticsAsync();

            ViewBag.PopularityStatistics = statistics;

            return View(books);
        }

        // Afiseaza statisticile si evaluarile individuale
        // pentru cartea selectata.
        public async Task<IActionResult> Details(int? id)
        {
            if (!id.HasValue)
            {
                return NotFound();
            }

            var book = await _bookService.GetBookById(id.Value);

            if (book == null)
            {
                return NotFound();
            }

            // Statisticile sunt calculate prin acelasi serviciu
            // utilizat pentru popularitatea din catalog.
            var statistics =
                await _bookPopularityService
                    .GetBookStatisticsAsync(book.BookId);

            // Incarcam numai evaluarile valide.
            // Cererile neevaluate sau respinse nu sunt incluse.
            var ratings = await _context.BookRatings
                .AsNoTracking()
                .Include(r => r.User)
                .Where(r =>
                    r.BookId == book.BookId &&
                    r.Rating.HasValue &&
                    r.Rating.Value >= 1 &&
                    r.Rating.Value <= 5 &&
                    !r.IsDismissed)
                .OrderByDescending(r => r.RatedAt)
                .ThenByDescending(r => r.BookRatingId)
                .ToListAsync();

            ViewBag.PopularityStatistics = statistics;
            ViewBag.BookRatings = ratings;

            return View(book);
        }
    }
}
