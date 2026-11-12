
using LibrarieOnline.Data;
using LibrarieOnline.Models;
using LibrarieOnline.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace LibrarieOnline.Services
{
    public class BookService : IBookService
    {
        private readonly IBookRepository _bookRepository;
        private readonly ApplicationDbContext _context;

        public BookService(
            IBookRepository bookRepository,
            ApplicationDbContext context)
        {
            _bookRepository = bookRepository;
            _context = context;
        }

        public async Task<List<Book>> GetAllBooks() =>
            await _bookRepository.GetAll();

        public async Task<Book?> GetBookById(int id) =>
            await _bookRepository.GetById(id);

        public async Task AddBook(Book book) =>
            await _bookRepository.Add(book);

        public async Task UpdateBook(Book book) =>
            await _bookRepository.Update(book);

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

        // Reaprovizionare automată cu alocare FIFO.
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

            // Stocul reprezintă disponibilul net,
            // după scăderea exemplarelor precomandate.
            book.Stock = checked(book.Stock + quantity);

            // Exemplarele nou sosite acoperă întâi
            // precomenzile, în ordinea plasării lor.
            int availableForPreorders = quantity;

            // Dacă există stoc pozitiv și precomenzi
            // vechi neactualizate, le putem reconcilia.
            if (oldStock > 0)
                availableForPreorders =
                    checked(availableForPreorders + oldStock);

            await AllocatePreordersAsync(
                book, availableForPreorders);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return true;
        }

        // Pentru precomenzile reaprovizionate anterior,
        // fără a adăuga artificial exemplare noi.
        public async Task<bool> SynchronizePreorders(int bookId)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var book = await _context.Books
                .FirstOrDefaultAsync(b => b.BookId == bookId);

            if (book == null)
                return false;

            // Folosim doar exemplarele deja disponibile.
            int availableForPreorders = Math.Max(0, book.Stock);

            await AllocatePreordersAsync(
                book, availableForPreorders);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return true;
        }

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

                // Notificarea este creată o singură dată,
                // la acoperirea integrală a precomenzii.
                if (item.PendingQuantity == 0 &&
                    item.Order != null &&
                    !string.IsNullOrWhiteSpace(item.Order.UserId))
                {
                    _context.Notifications.Add(new Notification
                    {
                        UserId = item.Order.UserId,
                        OrderId = item.OrderId,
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
}
