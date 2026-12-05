using LibrarieOnline.Data;
using LibrarieOnline.Models;
using Microsoft.EntityFrameworkCore;

namespace LibrarieOnline.Services
{
    public class BookRatingService
    {
        private readonly ApplicationDbContext _context;

        public BookRatingService(ApplicationDbContext context)
        {
            _context = context;
        }

        // Crearea unei solicitari de evaluare.
        public async Task CreateRatingRequestAsync(
            string userId, int bookId)
        {
            if (string.IsNullOrWhiteSpace(userId) || bookId <= 0)
                return;

            // Verificam si solicitarile adaugate in tranzactia curenta.
            bool existsLocally = _context.BookRatings.Local
                .Any(r =>
                    r.UserId == userId &&
                    r.BookId == bookId);

            if (existsLocally)
                return;

            // Verificam daca exista deja in baza de date.
            bool exists = await _context.BookRatings
                .AnyAsync(r =>
                    r.UserId == userId &&
                    r.BookId == bookId);

            if (exists)
                return;

            _context.BookRatings.Add(new BookRating
            {
                UserId = userId,
                BookId = bookId,
                Rating = null,
                IsDismissed = false,
                CreatedAt = DateTime.UtcNow,
                RatedAt = null
            });
        }
    }
}