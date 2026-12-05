
using LibrarieOnline.Data;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LibrarieOnline.Services
{
    public class BookPopularityService
    {
        private readonly ApplicationDbContext _context;

        public BookPopularityService(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Dictionary<int, BookPopularityStatistics>>
            GetAllStatisticsAsync()
        {
            return await _context.BookRatings
                .AsNoTracking()
                .Where(r =>
                    r.Rating.HasValue &&
                    r.Rating.Value >= 1 &&
                    r.Rating.Value <= 5 &&
                    !r.IsDismissed)
                .GroupBy(r => r.BookId)
                .Select(g => new BookPopularityStatistics
                {
                    BookId = g.Key,

                    PopularityScore = g.Sum(
                        r => r.Rating!.Value - 3),

                    AverageRating = g.Average(
                        r => (double)r.Rating!.Value),

                    RatingCount = g.Count(),

                    FiveStarCount = g.Count(
                        r => r.Rating == 5),

                    FourStarCount = g.Count(
                        r => r.Rating == 4),

                    ThreeStarCount = g.Count(
                        r => r.Rating == 3),

                    TwoStarCount = g.Count(
                        r => r.Rating == 2),

                    OneStarCount = g.Count(
                        r => r.Rating == 1)
                })
                .ToDictionaryAsync(r => r.BookId);
        }

        public async Task<BookPopularityStatistics>
            GetBookStatisticsAsync(int bookId)
        {
            var statistics = await GetAllStatisticsAsync();

            if (statistics.TryGetValue(bookId, out var result))
            {
                return result;
            }

            // Cartea nu a primit inca evaluari.
            return new BookPopularityStatistics
            {
                BookId = bookId
            };
        }
    }

    public class BookPopularityStatistics
    {
        public int BookId { get; set; }

        public int PopularityScore { get; set; }

        public double? AverageRating { get; set; }

        public int RatingCount { get; set; }

        public int FiveStarCount { get; set; }

        public int FourStarCount { get; set; }

        public int ThreeStarCount { get; set; }

        public int TwoStarCount { get; set; }

        public int OneStarCount { get; set; }
    }
}
