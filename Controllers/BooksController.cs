
using LibrarieOnline.Models;
using LibrarieOnline.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Http;

namespace LibrarieOnline.Controllers
{
    public class BooksController : Controller
    {
        private readonly IBookService _bookService;
        private readonly BookCoverService _bookCoverService;

        public BooksController(
            IBookService bookService,
            BookCoverService bookCoverService)
        {
            _bookService = bookService;
            _bookCoverService = bookCoverService;
        }

        public async Task<IActionResult> Index(string searchTerm)
        {
            if (!string.IsNullOrEmpty(searchTerm))
            {
                var searchedBooks =
                    await _bookService.SearchBooks(searchTerm);

                return View(searchedBooks);
            }

            var books = await _bookService.GetAllBooks();
            return View(books);
        }

        public async Task<IActionResult> Details(int? id)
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

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            ViewBag.Authors = new SelectList(
                await _bookService.GetAuthors(),
                "AuthorId",
                "Name");

            ViewBag.Categories = new SelectList(
                await _bookService.GetCategories(),
                "CategoryId",
                "Name");

            ViewBag.Publishers = new SelectList(
                await _bookService.GetPublishers(),
                "PublisherId",
                "Name");

            return View(new Book());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(
    Book book,
    IFormFile? coverFile)
        {
            book.CoverImagePath = null;
            ModelState.Remove(nameof(Book.CoverImagePath));

            if (ModelState.IsValid && coverFile != null)
            {
                try
                {
                    book.CoverImagePath =
                        await _bookCoverService.SaveCoverAsync(
                            coverFile);
                }
                catch (InvalidOperationException ex)
                {
                    ModelState.AddModelError(
                        "coverFile",
                        ex.Message);
                }
            }

            if (ModelState.IsValid)
            {
                await _bookService.AddBook(book);

                // Dupa adaugare, revenim la Catalogul Admin.
                return RedirectToAction("Index", "Catalog");
            }

            ViewBag.Authors = new SelectList(
                await _bookService.GetAuthors(),
                "AuthorId",
                "Name");

            ViewBag.Categories = new SelectList(
                await _bookService.GetCategories(),
                "CategoryId",
                "Name");

            ViewBag.Publishers = new SelectList(
                await _bookService.GetPublishers(),
                "PublisherId",
                "Name");

            return View(book);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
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

            ViewBag.Authors = new SelectList(
                await _bookService.GetAuthors(),
                "AuthorId",
                "Name");

            ViewBag.Categories = new SelectList(
                await _bookService.GetCategories(),
                "CategoryId",
                "Name");

            ViewBag.Publishers = new SelectList(
                await _bookService.GetPublishers(),
                "PublisherId",
                "Name");

            return View(book);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(
    int id,
    Book book,
    IFormFile? coverFile)
        {
            if (id != book.BookId)
            {
                return NotFound();
            }

            var existingBook =
                await _bookService.GetBookById(id);

            if (existingBook == null)
            {
                return NotFound();
            }

            // Pastram coperta existenta.
            book.CoverImagePath = existingBook.CoverImagePath;

            ModelState.Remove(nameof(Book.CoverImagePath));

            // Daca administratorul selecteaza o noua coperta.
            if (ModelState.IsValid && coverFile != null)
            {
                try
                {
                    book.CoverImagePath =
                        await _bookCoverService.SaveCoverAsync(
                            coverFile);
                }
                catch (InvalidOperationException ex)
                {
                    ModelState.AddModelError(
                        "coverFile",
                        ex.Message);
                }
            }

            if (ModelState.IsValid)
            {
                await _bookService.UpdateBook(book);

                return RedirectToAction("Index", "Catalog");
            }

            ViewBag.Authors = new SelectList(
                await _bookService.GetAuthors(),
                "AuthorId",
                "Name");

            ViewBag.Categories = new SelectList(
                await _bookService.GetCategories(),
                "CategoryId",
                "Name");

            ViewBag.Publishers = new SelectList(
                await _bookService.GetPublishers(),
                "PublisherId",
                "Name");

            return View(book);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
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

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _bookService.DeleteBook(id);

            return RedirectToAction("Index", "Catalog");
        }

        [Authorize]
        public IActionResult AddToCart(int id)
        {
            return RedirectToAction(
                "AddToCart",
                "Cos",
                new { id = id });
        }
    }
}
