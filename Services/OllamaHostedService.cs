using System.Diagnostics;

namespace LibrarieOnline.Services
{
    public class OllamaHostedService : BackgroundService
    {
        private readonly ILogger<OllamaHostedService> _logger;

        private readonly HttpClient _httpClient = new()
        {
            BaseAddress = new Uri("http://127.0.0.1:11434/"),
            Timeout = TimeSpan.FromSeconds(3)
        };

        private Process? _ollamaProcess;

        private readonly string _ollamaPath = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "Programs",
            "Ollama",
            "ollama.exe");

        public OllamaHostedService(
            ILogger<OllamaHostedService> logger)
        {
            _logger = logger;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            await Task.Yield();

            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    try
                    {
                        bool isRunning =
                            await IsOllamaRunningAsync(stoppingToken);

                        if (!isRunning)
                        {
                            if (_ollamaProcess == null ||
                                _ollamaProcess.HasExited)
                            {
                                _ollamaProcess?.Dispose();
                                _ollamaProcess = null;

                                StartOllama();
                            }
                        }
                    }
                    catch (OperationCanceledException)
                        when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(
                            ex,
                            "Eroare la verificarea serviciului Ollama.");
                    }

                    await Task.Delay(
                        TimeSpan.FromSeconds(10),
                        stoppingToken);
                }
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
            }
            finally
            {
                StopOllama();
                _httpClient.Dispose();
            }
        }

        private async Task<bool> IsOllamaRunningAsync(
            CancellationToken stoppingToken)
        {
            try
            {
                using var response = await _httpClient.GetAsync(
                    "api/tags",
                    stoppingToken);

                return response.IsSuccessStatusCode;
            }
            catch (HttpRequestException)
            {
                return false;
            }
            catch (OperationCanceledException)
                when (!stoppingToken.IsCancellationRequested)
            {
                return false;
            }
        }

        private void StartOllama()
        {
            if (!File.Exists(_ollamaPath))
            {
                _logger.LogError(
                    "Executabilul Ollama nu exista: {Path}",
                    _ollamaPath);

                return;
            }

            var startInfo = new ProcessStartInfo
            {
                FileName = _ollamaPath,
                Arguments = "serve",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            startInfo.Environment["OLLAMA_HOST"] =
                "127.0.0.1:11434";

            startInfo.Environment["OLLAMA_NO_CLOUD"] = "1";

            var process = new Process
            {
                StartInfo = startInfo
            };

            process.OutputDataReceived += (_, e) =>
            {
                if (!string.IsNullOrWhiteSpace(e.Data))
                {
                    _logger.LogInformation(
                        "Ollama: {Message}", e.Data);
                }
            };

            process.ErrorDataReceived += (_, e) =>
            {
                if (!string.IsNullOrWhiteSpace(e.Data))
                {
                    _logger.LogInformation(
                        "Ollama: {Message}", e.Data);
                }
            };

            try
            {
                if (!process.Start())
                {
                    process.Dispose();
                    return;
                }
            }
            catch
            {
                process.Dispose();
                throw;
            }

            _ollamaProcess = process;

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            _logger.LogInformation(
                "Serverul Ollama a fost pornit automat.");
        }

        private void StopOllama()
        {
            if (_ollamaProcess == null)
            {
                return;
            }

            try
            {
                if (!_ollamaProcess.HasExited)
                {
                    _ollamaProcess.Kill(entireProcessTree: true);
                    _ollamaProcess.WaitForExit(5000);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Serverul Ollama nu a putut fi oprit normal.");
            }
            finally
            {
                _ollamaProcess.Dispose();
                _ollamaProcess = null;
            }
        }
    }
}