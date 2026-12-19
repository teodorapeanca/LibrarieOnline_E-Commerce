using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace LibrarieOnline.Controllers
{
    [Authorize(Roles = "User")]
    public class SpeechRecognitionController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        private const long MaxAudioSize = 10 * 1024 * 1024;

        public SpeechRecognitionController(
            IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(11 * 1024 * 1024)]
        public async Task<IActionResult> Transcribe(
            IFormFile? audio,
            CancellationToken cancellationToken)
        {
            if (audio == null || audio.Length == 0)
            {
                return BadRequest(new
                {
                    message = "Inregistrarea audio este goala."
                });
            }

            if (audio.Length > MaxAudioSize)
            {
                return StatusCode(413, new
                {
                    message = "Inregistrarea audio este prea mare."
                });
            }

            try
            {
                var client = _httpClientFactory
                    .CreateClient("LibrarieOnlineSTT");

                using var formContent =
                    new MultipartFormDataContent();

                using var audioStream = audio.OpenReadStream();

                using var audioContent =
                    new StreamContent(audioStream);

                audioContent.Headers.ContentType =
                    new MediaTypeHeaderValue(
                        "application/octet-stream");

                formContent.Add(
                    audioContent,
                    "audio",
                    "recording.audio");

                using var response = await client.PostAsync(
                    "transcribe",
                    formContent,
                    cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    return StatusCode(503, new
                    {
                        message = "Serviciul de recunoastere vocala nu a putut procesa inregistrarea."
                    });
                }

                var result = await response.Content
                    .ReadFromJsonAsync<TranscriptionResult>(
                        cancellationToken: cancellationToken);

                if (result == null ||
                    string.IsNullOrWhiteSpace(result.Text))
                {
                    return BadRequest(new
                    {
                        message = "Nu a fost detectat niciun mesaj vocal."
                    });
                }

                return Json(new
                {
                    text = result.Text,
                    language = result.Language
                });
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                return new EmptyResult();
            }
            catch (OperationCanceledException)
            {
                return StatusCode(504, new
                {
                    message = "Transcrierea a durat prea mult."
                });
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, new
                {
                    message = "Serviciul Whisper nu este disponibil."
                });
            }
        }

        public class TranscriptionResult
        {
            public string Text { get; set; } = string.Empty;

            public string Language { get; set; } = "ro";
        }
    }
}