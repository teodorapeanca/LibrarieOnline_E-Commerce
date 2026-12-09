using System.Security.Claims;
using System.Text.Json;
using LibrarieOnline.Models;
using LibrarieOnline.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibrarieOnline.Controllers
{
    [Authorize(Roles = "User")]
    public class SemanticSearchController : Controller
    {
        private readonly SemanticSearchService _semanticSearchService;
        private readonly IBookService _bookService;
        private readonly OllamaService _ollamaService;
        private readonly ILogger<SemanticSearchController> _logger;

        public SemanticSearchController(
            SemanticSearchService semanticSearchService,
            IBookService bookService,
            OllamaService ollamaService,
            ILogger<SemanticSearchController> logger)
        {
            _semanticSearchService = semanticSearchService;
            _bookService = bookService;
            _ollamaService = ollamaService;
            _logger = logger;
        }

        private string ConversationKey =>
            "AIConversation_" +
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        private string BudgetKey =>
            "AIBudget_" +
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        private List<OllamaMessage> GetConversation()
        {
            var json = HttpContext.Session.GetString(ConversationKey);

            if (string.IsNullOrWhiteSpace(json))
            {
                return new List<OllamaMessage>();
            }

            return JsonSerializer.Deserialize<List<OllamaMessage>>(json)
                ?? new List<OllamaMessage>();
        }

        private void SaveConversation(List<OllamaMessage> conversation)
        {
            // Limitam istoricul pentru a evita supraincarcarea modelului.
            var recentMessages = conversation.TakeLast(12).ToList();

            HttpContext.Session.SetString(
                ConversationKey,
                JsonSerializer.Serialize(recentMessages));
        }

        private decimal? GetBudget()
        {
            var json = HttpContext.Session.GetString(BudgetKey);

            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            return JsonSerializer.Deserialize<decimal?>(json);
        }

        private void SaveBudget(decimal? budget)
        {
            if (budget.HasValue)
            {
                HttpContext.Session.SetString(
                    BudgetKey,
                    JsonSerializer.Serialize(budget.Value));
            }
            else
            {
                HttpContext.Session.Remove(BudgetKey);
            }
        }

        private decimal? ResolveBudget(
            OllamaAnalysisResult analysis,
            decimal? currentBudget)
        {
            switch (analysis.BudgetAction)
            {
                case "set":
                    if (analysis.MaxPrice.HasValue &&
                        analysis.MaxPrice.Value >= 0)
                    {
                        return analysis.MaxPrice.Value;
                    }

                    return currentBudget;

                case "remove":
                    return null;

                case "keep":
                default:
                    return currentBudget;
            }
        }

        private void InitializeView(List<OllamaMessage> conversation)
        {
            ViewBag.Query = "";
            ViewBag.Results = new List<Book>();
            ViewBag.SearchPerformed = false;
            ViewBag.Conversation = conversation;
            ViewBag.MaxPrice = GetBudget();
        }

        [HttpGet]
        public IActionResult Index()
        {
            var conversation = GetConversation();

            InitializeView(conversation);

            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(string? query)
        {
            var conversation = GetConversation();

            InitializeView(conversation);

            ViewBag.Query = query;

            if (string.IsNullOrWhiteSpace(query))
            {
                return View();
            }

            query = query.Trim();

            if (query.Length > 1000)
            {
                ModelState.AddModelError(
                    "",
                    "Mesajul nu poate depăși 1000 de caractere.");

                return View();
            }

            // Preluam bugetul memorat independent de istoricul AI.
            decimal? currentBudget = GetBudget();

            conversation.Add(new OllamaMessage
            {
                Role = "user",
                Content = query
            });

            OllamaAnalysisResult analysis;

            try
            {
                // Transmitem modelului si bugetul memorat.
                analysis = await _ollamaService
                    .AnalyzeConversationAsync(
                        conversation,
                        HttpContext.RequestAborted,
                        currentBudget);
            }
            catch (Exception ex) when (
                ex is HttpRequestException ||
                ex is TaskCanceledException ||
                ex is JsonException ||
                ex is InvalidOperationException)
            {
                _logger.LogWarning(
                    ex,
                    "Analiza conversationala Ollama nu este disponibila.");

                ViewBag.Error =
                    "Asistentul conversațional nu este disponibil momentan. " +
                    "Preferințele tale nu pot fi interpretate în siguranță. " +
                    "Te rugăm să încerci din nou.";

                conversation.RemoveAt(conversation.Count - 1);

                return View();
            }

            // Stabilim bugetul efectiv pe baza actiunii identificate.
            decimal? effectiveBudget =
                ResolveBudget(analysis, currentBudget);

            _logger.LogInformation(
                "Memorie buget AI: actiune = {Action}, " +
                "buget anterior = {PreviousBudget}, " +
                "buget efectiv = {EffectiveBudget}",
                analysis.BudgetAction,
                currentBudget,
                effectiveBudget);

            // Daca informatiile sunt insuficiente,
            // pastram bugetul si solicitam o clarificare.
            if (analysis.NeedsClarification)
            {
                conversation.Add(new OllamaMessage
                {
                    Role = "assistant",
                    Content = analysis.Question ??
                        "Îmi poți spune mai multe despre cartea pe care o cauți?"
                });

                SaveBudget(effectiveBudget);
                SaveConversation(conversation);

                ViewBag.MaxPrice = effectiveBudget;
                ViewBag.Conversation = conversation;
                ViewBag.Query = "";

                ModelState.Clear();

                return View();
            }
            try
            {
                // Preluam exclusiv cartile reale din baza de date.
                var books = await _bookService.GetAllBooks();

                // Aplicam bugetul memorat inainte de cautarea semantica.
                if (effectiveBudget.HasValue)
                {
                    books = books
                        .Where(b => b.Price <= effectiveBudget.Value)
                        .ToList();
                }

                ViewBag.MaxPrice = effectiveBudget;
                ViewBag.SearchPerformed = true;

                var orderedBooks = new List<Book>();

                if (books.Count > 0)
                {
                    // E5 identifica volumele relevante,
                    // iar BGE le ordoneaza dupa relevanta.
                    var aiResults = await _semanticSearchService
                        .SearchAsync(analysis.SearchQuery, books);

                    var booksById = books.ToDictionary(b => b.BookId);

                    orderedBooks = aiResults
                        .Where(r => booksById.ContainsKey(r.BookId))
                        .Select(r => booksById[r.BookId])
                        .DistinctBy(b => b.BookId)
                        .ToList();
                }

                ViewBag.Results = orderedBooks;

                string assistantResponse;

                if (orderedBooks.Count > 0)
                {
                    assistantResponse =
                        "Am găsit câteva cărți din catalogul nostru " +
                        "care ar putea corespunde preferințelor tale.";

                    if (effectiveBudget.HasValue)
                    {
                        assistantResponse +=
                            $" Am respectat bugetul de maximum " +
                            $"{effectiveBudget.Value:0.00} lei pe carte.";
                    }

                    assistantResponse +=
                        "\n\nCărțile selectate:\n" +
                        string.Join(
                            "\n",
                            orderedBooks.Select(b => "- " + b.Title));
                }
                else
                {
                    assistantResponse =
                        "Nu am găsit cărți care să corespundă " +
                        "criteriilor tale.";

                    if (effectiveBudget.HasValue)
                    {
                        assistantResponse +=
                            $" Bugetul tău rămâne de maximum " +
                            $"{effectiveBudget.Value:0.00} lei pe carte.";
                    }

                    assistantResponse +=
                        " Putem încerca alte preferințe sau un alt buget.";
                }

                conversation.Add(new OllamaMessage
                {
                    Role = "assistant",
                    Content = assistantResponse
                });

                // Salvam separat bugetul si istoricul conversatiei.
                SaveBudget(effectiveBudget);
                SaveConversation(conversation);

                ViewBag.Conversation = conversation;
                ViewBag.Query = "";

                ModelState.Clear();
            }
            catch (Exception ex) when (
                ex is HttpRequestException ||
                ex is TaskCanceledException ||
                ex is InvalidOperationException ||
                ex is JsonException)
            {
                _logger.LogWarning(
                    ex,
                    "Cautarea semantica nu a putut fi finalizata.");

                ViewBag.Error =
                    "Căutarea nu a putut fi finalizată momentan. " +
                    "Te rugăm să încerci din nou.";

                ViewBag.SearchPerformed = false;
                ViewBag.MaxPrice = currentBudget;

                conversation.RemoveAt(conversation.Count - 1);
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ResetConversation()
        {
            // Stergem atat istoricul, cat si bugetul memorat.
            HttpContext.Session.Remove(ConversationKey);
            HttpContext.Session.Remove(BudgetKey);

            return RedirectToAction(nameof(Index));
        }
    }
}