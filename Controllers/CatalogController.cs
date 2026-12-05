
using LibrarieOnline.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LibrarieOnline.Controllers
{
    public class CatalogController : Controller
    {
        private readonly IBookService _bookService;
        private readonly BookPopularityService _bookPopularityService;

        public CatalogController(
            IBookService bookService,
            BookPopularityService bookPopularityService)
        {
            _bookService = bookService;
            _bookPopularityService = bookPopularityService;
        }

        public async Task<IActionResult> Index(
            int? id,
            decimal? maxPrice,
            string? availability,
            int[]? authorIds,
            int[]? categoryIds,
            int[]? publisherIds,
            string? sortOrder)
        {
            var books = (await _bookService.GetAllBooks()).ToList();

            // 1. Filtrare dupa pret
            if (maxPrice.HasValue && maxPrice.Value > 0)
            {
                books = books
                    .Where(b => b.Price <= maxPrice.Value)
                    .ToList();
            }

            // 2. Filtrare dupa disponibilitate
            if (availability == "in-stock")
            {
                books = books
                    .Where(b => b.Stock > 0)
                    .ToList();
            }
            else if (availability == "out-of-stock")
            {
                books = books
                    .Where(b => b.Stock <= 0)
                    .ToList();
            }

            // 3. Pregatim selectiile multiple
            var selectedAuthorIds = (authorIds ?? Array.Empty<int>())
                .Where(x => x > 0)
                .Distinct()
                .ToArray();

            var selectedCategoryIds = (categoryIds ?? Array.Empty<int>())
                .Where(x => x > 0)
                .Distinct()
                .ToArray();

            var selectedPublisherIds = (publisherIds ?? Array.Empty<int>())
                .Where(x => x > 0)
                .Distinct()
                .ToArray();

            // 4. Filtrare multipla pentru Admin si User

            // Autori
            if (selectedAuthorIds.Length > 0)
            {
                books = books
                    .Where(b => selectedAuthorIds.Contains(b.AuthorId))
                    .ToList();
            }

            // Categorii
            if (selectedCategoryIds.Length > 0)
            {
                books = books
                    .Where(b => selectedCategoryIds.Contains(b.CategoryId))
                    .ToList();
            }

            // Edituri
            if (selectedPublisherIds.Length > 0)
            {
                books = books
                    .Where(b => selectedPublisherIds.Contains(b.PublisherId))
                    .ToList();
            }

            // 5. Incarcam optiunile pentru filtre
            bool isAdmin = User.IsInRole("Admin");
            bool isUser = User.IsInRole("User");

            if (isAdmin || isUser)
            {
                ViewBag.Authors = await _bookService.GetAuthors();
                ViewBag.Categories = await _bookService.GetCategories();
                ViewBag.Publishers = await _bookService.GetPublishers();
            }

            // 6. Pregatim statisticile de popularitate
            sortOrder = sortOrder?.Trim().ToLowerInvariant();

            var ratingStatistics =
                new Dictionary<int, BookPopularityStatistics>();

            // Adminul vede statisticile indiferent de sortare.
            // Pentru User si vizitatori, statisticile sunt necesare
            // atunci cand se solicita sortarea dupa popularitate.
            if (isAdmin || sortOrder == "popularity")
            {
                ratingStatistics =
                    await _bookPopularityService.GetAllStatisticsAsync();
            }

            // Transmitem statisticile catre interfata Adminului.
            if (isAdmin)
            {
                ViewBag.PopularityStatistics = ratingStatistics;
            }

            // 7. Sortare
            if (sortOrder == "popularity")
            {
                books = books

                    // Criteriul 1: punctajul total de popularitate.
                    // Cartile neevaluate au punctajul zero.
                    .OrderByDescending(b =>
                        ratingStatistics.TryGetValue(
                            b.BookId, out var statistics)
                            ? statistics.PopularityScore
                            : 0)

                    // Criteriul 2: media evaluarilor.
                    .ThenByDescending(b =>
                        ratingStatistics.TryGetValue(
                            b.BookId, out var statistics)
                            ? statistics.AverageRating ?? 0.0
                            : 0.0)

                    // Criteriul 3: numarul evaluarilor.
                    .ThenByDescending(b =>
                        ratingStatistics.TryGetValue(
                            b.BookId, out var statistics)
                            ? statistics.RatingCount
                            : 0)

                    // Criteriul 4: titlul cartii.
                    .ThenBy(
                        b => (b.Title ?? "").Trim(),
                        StringComparer.CurrentCultureIgnoreCase)

                    .ThenBy(b => b.BookId)
                    .ToList();
            }
            else
            {
                books = sortOrder switch
                {
                    "price_asc" => books
                        .OrderBy(b => b.Price)
                        .ThenBy(
                            b => (b.Title ?? "").Trim(),
                            StringComparer.CurrentCultureIgnoreCase)
                        .ToList(),

                    "price_desc" => books
                        .OrderByDescending(b => b.Price)
                        .ThenBy(
                            b => (b.Title ?? "").Trim(),
                            StringComparer.CurrentCultureIgnoreCase)
                        .ToList(),

                    "title_asc" => books
                        .OrderBy(
                            b => (b.Title ?? "").Trim(),
                            StringComparer.CurrentCultureIgnoreCase)
                        .ToList(),

                    _ => books
                };
            }

            // 8. Pastram optiunile selectate
            ViewBag.SelectedBookId = id;
            ViewBag.SelectedMaxPrice = maxPrice;
            ViewBag.SelectedAvailability = availability;

            ViewBag.SelectedAuthorIds = selectedAuthorIds;
            ViewBag.SelectedCategoryIds = selectedCategoryIds;
            ViewBag.SelectedPublisherIds = selectedPublisherIds;

            ViewBag.SelectedSortOrder = sortOrder;

            return View(books);
        }

        public async Task<IActionResult> Detalii(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var book = await _bookService.GetBookById(id.Value);

            if (book == null)
            {
                return NotFound();
            }

            return View(book);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddStock(
            int bookId,
            int quantity)
        {
            if (quantity <= 0)
            {
                TempData["ErrorMessage"] =
                    "Introdu o cantitate mai mare decât 0.";

                return RedirectToBook(bookId);
            }

            var success = await _bookService.AddStock(
                bookId, quantity);

            if (success)
            {
                TempData["SuccessMessage"] =
                    $"Stocul a fost suplimentat cu {quantity} exemplare.";
            }
            else
            {
                TempData["ErrorMessage"] =
                    "Aprovizionarea nu a putut fi realizată.";
            }

            return RedirectToBook(bookId);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SynchronizePreorders(
            int bookId)
        {
            var success =
                await _bookService.SynchronizePreorders(bookId);

            if (success)
            {
                TempData["SuccessMessage"] =
                    "Precomenzile au fost verificate și sincronizate.";
            }
            else
            {
                TempData["ErrorMessage"] =
                    "Sincronizarea precomenzilor nu a putut fi realizată.";
            }

            return RedirectToBook(bookId);
        }

        // Revine la cartea modificata, nu la inceputul paginii.
        private IActionResult RedirectToBook(int bookId)
        {
            var url = Url.Action(
                nameof(Index),
                "Catalog",
                new { id = bookId });

            if (string.IsNullOrEmpty(url))
            {
                return RedirectToAction(nameof(Index));
            }

            return Redirect(url + "#carte-" + bookId);
        }
    }
}
