using LibrarieOnline.Models;
using System.Net.Http.Json;

namespace LibrarieOnline.Services
{
    public class SemanticSearchService
    {
        private readonly HttpClient _httpClient;

        public SemanticSearchService(
            IHttpClientFactory httpClientFactory)
        {
            _httpClient =
                httpClientFactory.CreateClient("LibrarieOnlineAI");
        }

        // Asteptam initializarea completa a serviciului AI.
        private async Task WaitForAIAsync()
        {
            using var timeout =
                new CancellationTokenSource(
                    TimeSpan.FromMinutes(5));

            try
            {
                while (!timeout.IsCancellationRequested)
                {
                    try
                    {
                        using var response =
                            await _httpClient.GetAsync(
                                "docs", timeout.Token);

                        if (response.IsSuccessStatusCode)
                        {
                            return;
                        }
                    }
                    catch (HttpRequestException)
                    {
                        // Serverul Python inca nu este disponibil.
                    }
                    catch (OperationCanceledException)
                        when (!timeout.IsCancellationRequested)
                    {
                        // Incercam din nou.
                    }

                    await Task.Delay(
                        TimeSpan.FromSeconds(2),
                        timeout.Token);
                }
            }
            catch (OperationCanceledException)
                when (timeout.IsCancellationRequested)
            {
                // Timpul maxim de asteptare a fost depasit.
            }

            throw new InvalidOperationException(
                "Serviciul AI nu a putut fi initializat. " +
                "Te rugam sa incerci din nou.");
        }

        public async Task<List<SemanticSearchResult>> SearchAsync(
            string query,
            List<Book> books)
        {
            if (string.IsNullOrWhiteSpace(query) ||
                books.Count == 0)
            {
                return new List<SemanticSearchResult>();
            }

            // Verificam disponibilitatea serverului AI.
            await WaitForAIAsync();

            var request = new
            {
                query = query,
                books = books.Select(b => new
                {
                    bookId = b.BookId,
                    title = b.Title,
                    author = b.Author?.Name ?? "",
                    category = b.Category?.Name ?? "",
                    description = b.Description ?? ""
                }).ToList()
            };

            using var response =
                await _httpClient.PostAsJsonAsync(
                    "search", request);

            response.EnsureSuccessStatusCode();

            var result = await response.Content
                .ReadFromJsonAsync<SemanticSearchResponse>();

            return result?.Results
                ?? new List<SemanticSearchResult>();
        }
    }

    public class SemanticSearchResponse
    {
        public List<SemanticSearchResult> Results { get; set; }
            = new();
    }

    public class SemanticSearchResult
    {
        public int BookId { get; set; }

        public double Score { get; set; }
    }
}