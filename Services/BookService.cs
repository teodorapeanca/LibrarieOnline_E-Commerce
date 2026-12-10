using LibrarieOnline.Data;
using LibrarieOnline.Models;
using LibrarieOnline.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace LibrarieOnline.Services
{
    public class BookService : IBookService
    {
        private readonly IBookRepository _bookRepository;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly BookRatingService _bookRatingService;

        public BookService(
            IBookRepository bookRepository,
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            BookRatingService bookRatingService)
        {
            _bookRepository = bookRepository;
            _context = context;
            _userManager = userManager;
            _bookRatingService = bookRatingService;
        }

        public async Task<List<Book>> GetAllBooks() =>
            await _bookRepository.GetAll();

        public async Task<Book?> GetBookById(int id) =>
            await _bookRepository.GetById(id);

        public async Task AddBook(Book book) =>
            await _bookRepository.Add(book);

        // Editarea datelor cartii fara modificarea stocului.
        public async Task UpdateBook(Book book)
        {
            var existingBook = await _context.Books
                .FirstOrDefaultAsync(
                    b => b.BookId == book.BookId);

            if (existingBook == null)
                return;

            existingBook.Title = book.Title;
            existingBook.Price = book.Price;
            existingBook.AuthorId = book.AuthorId;
            existingBook.CategoryId = book.CategoryId;
            existingBook.PublisherId = book.PublisherId;
            existingBook.Description = book.Description;
            existingBook.ISBN = book.ISBN;

            // Salvam coperta cartii.
            existingBook.CoverImagePath = book.CoverImagePath;

            // Stocul existent ramane neschimbat.

            await _context.SaveChangesAsync();
        }

        public async Task DeleteBook(int id) =>
            await _bookRepository.Delete(id);

        public async Task<bool> BookExists(int id) =>
            await _bookRepository.Exists(id);

        public async Task<List<Book>> SearchBooks(string searchTerm) =>
            await _bookRepository.SearchBooks(searchTerm);

        public async Task<List<Author>> GetAuthors() =>
            await _bookRepository.GetAuthors();

        public async Task<List<Category>> GetCategories() =>
            await _bookRepository.GetCategories();

        public async Task<List<Publisher>> GetPublishers() =>
            await _bookRepository.GetPublishers();

        public async Task AddToCart(int id)
        {
            var book = await _bookRepository.GetById(id);

            if (book != null)
                await _bookRepository.AddOrderWithItem(book);
        }
        // Reaprovizionare automata cu alocare FIFO.
        public async Task<bool> AddStock(int bookId, int quantity)
        {
            if (quantity <= 0)
                return false;

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var book = await _context.Books
                .FirstOrDefaultAsync(b => b.BookId == bookId);

            if (book == null)
                return false;

            int oldStock = book.Stock;

            book.Stock = checked(book.Stock + quantity);

            int availableForPreorders = quantity;

            if (oldStock > 0)
                availableForPreorders =
                    checked(availableForPreorders + oldStock);

            await AllocatePreordersAsync(
                book, availableForPreorders);

            await UpdateStockNotificationsAsync(
                book, oldStock);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return true;
        }

        // Sincronizarea precomenzilor existente.
        public async Task<bool> SynchronizePreorders(int bookId)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var book = await _context.Books
                .FirstOrDefaultAsync(b => b.BookId == bookId);

            if (book == null)
                return false;

            int availableForPreorders =
                Math.Max(0, book.Stock);

            await AllocatePreordersAsync(
                book, availableForPreorders);

            await UpdateStockNotificationsAsync(
                book, book.Stock);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return true;
        }

        // Alocarea exemplarelor in ordinea comenzilor.
        private async Task AllocatePreordersAsync(
            Book book, int availableQuantity)
        {
            if (availableQuantity <= 0)
                return;

            var pendingItems = await _context.OrderItems
                .Include(item => item.Order)
                .Where(item =>
                    item.BookId == book.BookId &&
                    item.PendingQuantity > 0)
                .OrderBy(item => item.Order!.OrderDate)
                .ThenBy(item => item.OrderItemId)
                .ToListAsync();

            foreach (var item in pendingItems)
            {
                if (availableQuantity == 0)
                    break;

                int allocated = Math.Min(
                    item.PendingQuantity,
                    availableQuantity);

                item.PendingQuantity -= allocated;
                availableQuantity -= allocated;

                // Generam solicitarea de evaluare atunci
                // cand cel putin un exemplar este acoperit.
                if (allocated > 0 &&
                    item.Quantity > item.PendingQuantity &&
                    item.Order != null &&
                    !string.IsNullOrWhiteSpace(item.Order.UserId))
                {
                    await _bookRatingService
                        .CreateRatingRequestAsync(
                            item.Order.UserId,
                            book.BookId);
                }

                if (item.PendingQuantity == 0)
                {
                    // Rezolvam notificarea de precomanda
                    // corespunzatoare comenzii si cartii.
                    var preorderNotifications =
                        await _context.Notifications
                            .Where(n =>
                                n.BookId == book.BookId &&
                                n.OrderId == item.OrderId &&
                                !n.IsResolved &&
                                n.Message.Contains("pe precomandă"))
                            .ToListAsync();

                    foreach (var notification
                        in preorderNotifications)
                    {
                        notification.IsResolved = true;
                    }

                    // Notificam clientul.
                    if (item.Order != null &&
                        !string.IsNullOrWhiteSpace(
                            item.Order.UserId))
                    {
                        _context.Notifications.Add(
                            new Notification
                            {
                                UserId = item.Order.UserId,
                                OrderId = item.OrderId,
                                BookId = book.BookId,
                                Message =
                                    $"Cartea „{book.Title}” din comanda " +
                                    $"#{item.OrderId} este disponibilă. " +
                                    "Precomanda a fost acoperită integral " +
                                    "și urmează să fie procesată.",
                                CreatedAt = DateTime.UtcNow,
                                IsRead = false
                            });
                    }
                }
            }
        }
        // Actualizarea alarmelor de stoc.
        private async Task UpdateStockNotificationsAsync(
            Book book, int oldStock)
        {
            var stockAlerts = await _context.Notifications
                .Where(n =>
                    n.BookId == book.BookId &&
                    !n.IsResolved &&
                    n.Message.StartsWith("Alarmă stoc:"))
                .ToListAsync();

            // Alarma este activa numai la stoc zero.
            if (book.Stock != 0 || oldStock < 0)
            {
                foreach (var notification in stockAlerts)
                {
                    notification.IsResolved = true;
                }
            }

            // Daca stocul trece de la negativ la zero,
            // generam o alarma noua pentru administratori.
            if (oldStock < 0 && book.Stock == 0)
            {
                var admins =
                    await _userManager.GetUsersInRoleAsync("Admin");

                foreach (var admin in admins)
                {
                    _context.Notifications.Add(
                        new Notification
                        {
                            UserId = admin.Id,
                            OrderId = null,
                            BookId = book.BookId,
                            Message =
                                $"Alarmă stoc: Cartea „{book.Title}” " +
                                "a ajuns la stoc 0.",
                            CreatedAt = DateTime.UtcNow,
                            IsRead = false,
                            IsResolved = false
                        });
                }
            }
        }
    }
}