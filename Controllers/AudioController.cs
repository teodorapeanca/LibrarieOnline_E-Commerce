using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;

namespace LibrarieOnline.Controllers
{
    [Authorize(Roles = "User")]
    public class AudioController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public AudioController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Speak(
            [FromBody] SpeechRequest? request,
            CancellationToken cancellationToken)
        {
            if (request == null ||
                string.IsNullOrWhiteSpace(request.Text))
            {
                return BadRequest("Textul este obligatoriu.");
            }

            if (request.Text.Length > 2000)
            {
                return BadRequest("Textul este prea lung.");
            }

            // Verificarea vitezei de pronuntare.
            if (!double.IsFinite(request.LengthScale) ||
                request.LengthScale < 0.8 ||
                request.LengthScale > 1.6)
            {
                return BadRequest(
                    "Viteza de pronunțare nu este validă.");
            }

            try
            {
                var client = _httpClientFactory
                    .CreateClient("LibrarieOnlineTTS");

                using var response = await client.PostAsJsonAsync(
                    "speak",
                    new
                    {
                        text = request.Text.Trim(),
                        length_scale = request.LengthScale
                    },
                    cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    return StatusCode(503,
                        "Serviciul audio nu este disponibil.");
                }

                var audioBytes = await response.Content
                    .ReadAsByteArrayAsync(cancellationToken);

                return File(audioBytes, "audio/wav");
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                // Utilizatorul a trecut la alt element.
                // Anularea cererii este normala.
                return new EmptyResult();
            }
            catch (OperationCanceledException)
            {
                return StatusCode(504,
                    "Serviciul audio nu a răspuns la timp.");
            }
            catch (HttpRequestException)
            {
                return StatusCode(503,
                    "Serviciul audio nu este disponibil.");
            }
        }

        public class SpeechRequest
        {
            public string Text { get; set; } = string.Empty;

            public double LengthScale { get; set; } = 1.0;
        }
    }
}