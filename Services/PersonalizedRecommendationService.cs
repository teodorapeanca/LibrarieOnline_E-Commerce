using LibrarieOnline.Data;
using LibrarieOnline.Models;
using Microsoft.EntityFrameworkCore;
using System.Net.Http.Json;

namespace LibrarieOnline.Services
{
    public class PersonalizedRecommendationService
    {
        private readonly ApplicationDbContext _context;
        private readonly HttpClient _httpClient;
        private readonly ILogger<PersonalizedRecommendationService> _logger;

        public PersonalizedRecommendationService(
            ApplicationDbContext context,
            IHttpClientFactory httpClientFactory,
            ILogger<PersonalizedRecommendationService> logger)
        {
            _context = context;
            _httpClient = httpClientFactory.CreateClient("LibrarieOnlineAI");
            _logger = logger;
        }

        public async Task<List<Book>> GetRecommendationsAsync(
            string userId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return new List<Book>();

            // Preluam evaluarile utilizatorului.
            var ratings = await _context.BookRatings
                .AsNoTracking()
                .Where(r =>
                    r.UserId == userId &&
                    r.Rating.HasValue &&
                    r.Rating.Value >= 1 &&
                    r.Rating.Value <= 5 &&
                    !r.IsDismissed)
                .ToDictionaryAsync(
                    r => r.BookId,
                    r => r.Rating!.Value,
                    cancellationToken);

            // Este necesara cel putin o evaluare pozitiva.
            if (!ratings.Values.Any(rating => rating >= 4))
                return new List<Book>();

            // Preluam catalogul complet.
            var books = await _context.Books
                .AsNoTracking()
                .Include(b => b.Author)
                .Include(b => b.Category)
                .Include(b => b.Publisher)
                .ToListAsync(cancellationToken);

            if (books.Count == 0)
                return new List<Book>();

            // Asteptam initializarea serviciului Python.
            await WaitForAIAsync(cancellationToken);

            // Pregatim datele pentru modelul E5.
            var request = new
            {
                books = books.Select(b => new
                {
                    bookId = b.BookId,
                    title = b.Title,
                    author = b.Author?.Name ?? "",
                    category = b.Category?.Name ?? "",
                    description = b.Description ?? ""
                }).ToList(),

                ratings = ratings
            };

            // Apelam algoritmul de recomandare personalizata.
            using var response = await _httpClient.PostAsJsonAsync(
                "recommend",
                request,
                cancellationToken);

            response.EnsureSuccessStatusCode();

            var result = await response.Content
                .ReadFromJsonAsync<PersonalizedRecommendationResponse>(
                    cancellationToken: cancellationToken);

            if (result == null)
                return new List<Book>();

            var booksById = books.ToDictionary(b => b.BookId);

            // Pastram ordinea stabilita de algoritmul AI.
            // Verificam suplimentar excluderea cartilor evaluate.
            var recommendations = result.Results
                .Where(r =>
                    booksById.ContainsKey(r.BookId) &&
                    !ratings.ContainsKey(r.BookId))
                .Select(r => r.BookId)
                .Distinct()
                .Take(3)
                .Select(id => booksById[id])
                .ToList();

            _logger.LogInformation(
                "Recomandari personalizate E5: {Count} carti selectate.",
                recommendations.Count);

            return recommendations;
        }

        private async Task WaitForAIAsync(
            CancellationToken cancellationToken)
        {
            using var timeout =
                CancellationTokenSource.CreateLinkedTokenSource(
                    cancellationToken);

            timeout.CancelAfter(TimeSpan.FromMinutes(5));

            try
            {
                while (!timeout.IsCancellationRequested)
                {
                    try
                    {
                        using var response = await _httpClient.GetAsync(
                            "health",
                            timeout.Token);

                        if (response.IsSuccessStatusCode)
                            return;
                    }
                    catch (HttpRequestException)
                    {
                        // Serviciul Python nu este inca disponibil.
                    }
                    catch (OperationCanceledException)
                        when (!timeout.IsCancellationRequested)
                    {
                        // Reincercam daca solicitarea a expirat.
                    }

                    await Task.Delay(
                        TimeSpan.FromSeconds(2),
                        timeout.Token);
                }
            }
            catch (OperationCanceledException)
                when (!cancellationToken.IsCancellationRequested)
            {
                // Timpul maxim de initializare a expirat.
            }

            cancellationToken.ThrowIfCancellationRequested();

            throw new InvalidOperationException(
                "Serviciul AI pentru recomandari nu a putut fi initializat.");
        }
    }

    public class PersonalizedRecommendationResponse
    {
        public List<PersonalizedRecommendationResult> Results
        {
            get;
            set;
        } = new();
    }

    public class PersonalizedRecommendationResult
    {
        public int BookId { get; set; }

        public double Score { get; set; }

        public double SemanticScore { get; set; }
    }
}