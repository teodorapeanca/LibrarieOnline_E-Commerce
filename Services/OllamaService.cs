




using System.Diagnostics;
using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text;
using System.Text.RegularExpressions;

namespace LibrarieOnline.Services
{
    public class OllamaService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<OllamaService> _logger;

        private const string ModelName = "gemma3:4b";

        public OllamaService(
            IHttpClientFactory httpClientFactory,
            ILogger<OllamaService> logger)
        {
            _httpClient = httpClientFactory.CreateClient("Ollama");
            _logger = logger;
        }

        public async Task<OllamaAnalysisResult> AnalyzeConversationAsync(
            List<OllamaMessage> conversation,
            CancellationToken cancellationToken = default,
            decimal? currentMaxPrice = null)
        {
            const string systemPrompt = """
                Esti asistentul unei librarii online.
                Analizeaza conversatia si raspunde numai prin JSON.

                Reguli:
                - Raspunde in romana, la persoana a doua singular.
                - Retine preferintele literare.
                - Schimba numai criteriile modificate de client.
                - Nu inventa preferinte, autori sau titluri.
                - Nu recomanda direct carti.
                - Daca cererea este vaga, pune o intrebare scurta.
                - Daca subiectul este clar, incepe cautarea.
                - Bugetul este optional.

                Reguli pentru buget:
                Analizeaza ULTIMUL mesaj al clientului.
                - keep: clientul nu modifica bugetul.
                - set: clientul stabileste un nou pret maxim.
                - remove: clientul renunta explicit la limita de pret.
                Schimbarea genului, autorului sau subiectului
                nu reprezinta schimbarea bugetului.

                Exemple:
                "Maximum 40 de lei" -> set, maxPrice 40.
                "Mai bine un roman istoric" -> keep, maxPrice null.
                "Bugetul meu este acum 20 de lei" -> set, maxPrice 20.
                "Nu mai conteaza pretul" -> remove, maxPrice null.

                Campuri:
                preferences: preferintele literare actuale.
                budgetAction: keep, set sau remove.
                maxPrice: noul pret maxim pe carte pentru set,
                altfel null.
                needsClarification: true daca lipsesc criterii literare.
                question: intrebare scurta sau null.
                searchQuery: criteriile literare actuale, fara pret
                si fara preferintele abandonate.

                Daca nu este necesara o clarificare,
                question este null si searchQuery nu este gol.
                """;

            string budgetContext = currentMaxPrice.HasValue
                ? currentMaxPrice.Value.ToString(
                    CultureInfo.InvariantCulture) + " lei"
                : "fara limita de pret";

            var messages = new List<OllamaMessage>
            {
                new OllamaMessage
                {
                    Role = "system",
                    Content = systemPrompt +
                        "\nBugetul memorat de aplicatie: " +
                        budgetContext + "."
                }
            };

            foreach (var message in conversation)
            {
                string content = message.Content;

                // Reducem formularile repetitive din istoric.
                if (message.Role == "assistant")
                {
                    content = content.Replace(
                        "Am găsit câteva cărți din catalogul nostru care ar putea corespunde preferințelor tale.",
                        "Recomandări:");

                    content = content.Replace(
                        "Am respectat bugetul de maximum",
                        "Buget maxim:");

                    content = content.Replace(
                        "Cărțile selectate:",
                        "");
                }

                messages.Add(new OllamaMessage
                {
                    Role = message.Role,
                    Content = content.Trim()
                });
            }

            var request = new
            {
                model = ModelName,

                messages = messages.Select(message => new
                {
                    role = message.Role,
                    content = message.Content
                }).ToList(),

                stream = false,

                format = new
                {
                    type = "object",

                    properties = new
                    {
                        preferences = new
                        {
                            type = "array",
                            items = new
                            {
                                type = "string"
                            }
                        },

                        budgetAction = new
                        {
                            type = "string",
                            @enum = new[]
                            {
                                "keep",
                                "set",
                                "remove"
                            }
                        },

                        maxPrice = new
                        {
                            type = new[] { "number", "null" },
                            minimum = 0
                        },

                        needsClarification = new
                        {
                            type = "boolean"
                        },

                        question = new
                        {
                            type = new[] { "string", "null" }
                        },

                        searchQuery = new
                        {
                            type = "string"
                        }
                    },

                    required = new[]
                    {
                        "preferences",
                        "budgetAction",
                        "maxPrice",
                        "needsClarification",
                        "question",
                        "searchQuery"
                    }
                },

                keep_alive = "60m",

                options = new
                {
                    temperature = 0.1,
                    num_ctx = 4096,
                    num_predict = 256
                }
            };

            var stopwatch = Stopwatch.StartNew();

            using var response = await _httpClient.PostAsJsonAsync(
                "api/chat",
                request,
                cancellationToken);

            response.EnsureSuccessStatusCode();

            var responseData =
                await response.Content.ReadFromJsonAsync<OllamaResponse>(
                    cancellationToken: cancellationToken);

            stopwatch.Stop();

            if (responseData != null)
            {
                _logger.LogInformation(
                    "Gemma AI: timp total = {Total:F2} secunde",
                    stopwatch.Elapsed.TotalSeconds);

                _logger.LogInformation(
                    "Gemma AI: incarcare model = {Load:F2} secunde",
                    responseData.LoadDuration / 1_000_000_000.0);

                _logger.LogInformation(
                    "Gemma AI: analiza mesajelor = {Prompt:F2} secunde",
                    responseData.PromptEvalDuration / 1_000_000_000.0);

                _logger.LogInformation(
                    "Gemma AI: generare raspuns = {Generation:F2} secunde",
                    responseData.EvalDuration / 1_000_000_000.0);

                _logger.LogInformation(
                    "Gemma AI: tokenuri analizate = {Tokens}",
                    responseData.PromptEvalCount);

                _logger.LogInformation(
                    "Gemma AI: tokenuri generate = {Tokens}",
                    responseData.EvalCount);
            }

            string? contentResult = responseData?.Message?.Content;

            if (string.IsNullOrWhiteSpace(contentResult))
            {
                throw new InvalidOperationException(
                    "Modelul AI nu a returnat un raspuns.");
            }

            var result = JsonSerializer.Deserialize<OllamaAnalysisResult>(
                contentResult,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            if (result == null)
            {
                throw new InvalidOperationException(
                    "Raspunsul AI nu a putut fi interpretat.");
            }

            result.Preferences ??= new List<string>();

            // Validam actiunea referitoare la buget.
            result.BudgetAction =
                result.BudgetAction?.Trim().ToLowerInvariant()
                ?? "keep";

            if (result.BudgetAction != "keep" &&
                result.BudgetAction != "set" &&
                result.BudgetAction != "remove")
            {
                result.BudgetAction = "keep";
            }

            // Nu permitem eliminarea bugetului fara o cerere explicita.
            string lastMessage = conversation.LastOrDefault(m => m.Role == "user")?.Content ?? "";
            string normalized = string.Concat(lastMessage.ToLowerInvariant()
                .Normalize(NormalizationForm.FormD)
                .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark));
            normalized = Regex.Replace(normalized, @"\s+", " ").Trim();

            bool explicitRemoval = Regex.IsMatch(normalized,
                @"^(?:(?:de fapt|acum)[, ]+)?(?:nu mai conteaza pretul|pretul nu mai conteaza|nu mai conteaza bugetul|bugetul nu mai conteaza|nu mai am (?:nicio |nici o )?limita de (?:pret|buget)|fara limita de (?:pret|buget)|renunt la (?:limita de pret|buget)|indiferent de pret)[.! ]*$");

            if (explicitRemoval)
            {
                result.BudgetAction = "remove";
            }
            else if (result.BudgetAction == "remove")
            {
                result.BudgetAction = "keep";
                _logger.LogInformation("Protectie buget AI: remove a fost inlocuit cu keep.");
            }

            // Un buget invalid nu trebuie sa stearga
            // bugetul memorat anterior.
            if (result.BudgetAction == "set" &&
                (!result.MaxPrice.HasValue ||
                 result.MaxPrice.Value < 0))
            {
                result.BudgetAction = "keep";
                result.MaxPrice = null;
            }

            if (result.BudgetAction != "set")
            {
                result.MaxPrice = null;
            }

            _logger.LogInformation(
                "Gemma AI: actiune buget = {Action}, " +
                "buget anterior = {PreviousBudget}, " +
                "buget nou = {NewBudget}",
                result.BudgetAction,
                currentMaxPrice,
                result.MaxPrice);

            if (result.NeedsClarification)
            {
                if (string.IsNullOrWhiteSpace(result.Question))
                {
                    result.Question =
                        "Îmi poți spune mai multe despre ce fel de carte cauți?";
                }
            }
            else
            {
                result.Question = null;

                if (string.IsNullOrWhiteSpace(result.SearchQuery))
                {
                    result.SearchQuery = string.Join(
                        ", ",
                        result.Preferences);
                }

                if (string.IsNullOrWhiteSpace(result.SearchQuery))
                {
                    result.NeedsClarification = true;

                    result.Question =
                        "Ce gen literar sau subiect te interesează?";
                }
            }

            return result;
        }
    }

    public class OllamaMessage
    {
        public string Role { get; set; } = "";

        public string Content { get; set; } = "";
    }

    public class OllamaResponse
    {
        public OllamaMessage? Message { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("load_duration")]
        public long LoadDuration { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("prompt_eval_duration")]
        public long PromptEvalDuration { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("eval_duration")]
        public long EvalDuration { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("prompt_eval_count")]
        public int PromptEvalCount { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("eval_count")]
        public int EvalCount { get; set; }
    }

    public class OllamaAnalysisResult
    {
        public string Intent { get; set; } = "";

        public List<string> Preferences { get; set; } = new();

        public string BudgetAction { get; set; } = "keep";

        public decimal? MaxPrice { get; set; }

        public bool NeedsClarification { get; set; }

        public string? Question { get; set; }

        public string SearchQuery { get; set; } = "";
    }
}




