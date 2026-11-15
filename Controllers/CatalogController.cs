
using LibrarieOnline.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace LibrarieOnline.Controllers
{
    public class CatalogController : Controller
    {
        private readonly IBookService _bookService;

        public CatalogController(IBookService bookService)
        {
            _bookService = bookService;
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
            if (User.IsInRole("Admin") || User.IsInRole("User"))
            {
                ViewBag.Authors = await _bookService.GetAuthors();
                ViewBag.Categories = await _bookService.GetCategories();
                ViewBag.Publishers = await _bookService.GetPublishers();
            }

            // 6. Sortare
            sortOrder = sortOrder?.Trim().ToLowerInvariant();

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

                // Popularitatea nu este implementata inca
                "popularity" => books,

                _ => books
            };

            // 7. Pastram optiunile selectate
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
