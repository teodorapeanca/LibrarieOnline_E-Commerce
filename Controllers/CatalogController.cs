
using LibrarieOnline.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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
            int? authorId,
            int? categoryId,
            int? publisherId)
        {
            var books = await _bookService.GetAllBooks();

            // Filtrele existente, pentru Admin si User.
            if (maxPrice.HasValue && maxPrice.Value > 0)
            {
                books = books
                    .Where(b => b.Price <= maxPrice.Value)
                    .ToList();
            }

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

            // Filtre suplimentare doar pentru User.
            if (User.IsInRole("User"))
            {
                if (authorId.HasValue && authorId.Value > 0)
                {
                    books = books
                        .Where(b => b.AuthorId == authorId.Value)
                        .ToList();
                }

                if (categoryId.HasValue && categoryId.Value > 0)
                {
                    books = books
                        .Where(b => b.CategoryId == categoryId.Value)
                        .ToList();
                }

                if (publisherId.HasValue && publisherId.Value > 0)
                {
                    books = books
                        .Where(b => b.PublisherId == publisherId.Value)
                        .ToList();
                }

                // Liste complete din baza de date.
                ViewBag.Authors = await _bookService.GetAuthors();
                ViewBag.Categories = await _bookService.GetCategories();
                ViewBag.Publishers = await _bookService.GetPublishers();
            }

            // Pastram selectiile dupa aplicarea filtrelor.
            ViewBag.SelectedBookId = id;
            ViewBag.SelectedMaxPrice = maxPrice;
            ViewBag.SelectedAvailability = availability;

            ViewBag.SelectedAuthorId = authorId;
            ViewBag.SelectedCategoryId = categoryId;
            ViewBag.SelectedPublisherId = publisherId;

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

                return RedirectToAction(nameof(Index));
            }

            var success =
                await _bookService.AddStock(bookId, quantity);

            if (!success)
            {
                TempData["ErrorMessage"] =
                    "Aprovizionarea nu a putut fi realizată.";
            }
            else
            {
                TempData["SuccessMessage"] =
                    $"Stocul a fost suplimentat cu {quantity} exemplare.";
            }

            return RedirectToAction(
                nameof(Index),
                new { id = bookId });
        }

        // Pastram temporar actiunea pentru compatibilitate.
        // Butonul de sincronizare a fost eliminat din Catalog.
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SynchronizePreorders(int bookId)
        {
            var success =
                await _bookService.SynchronizePreorders(bookId);

            if (!success)
            {
                TempData["ErrorMessage"] =
                    "Sincronizarea precomenzilor nu a putut fi realizată.";
            }
            else
            {
                TempData["SuccessMessage"] =
                    "Precomenzile au fost verificate și sincronizate.";
            }

            return RedirectToAction(
                nameof(Index),
                new { id = bookId });
        }
    }
}
