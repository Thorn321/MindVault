using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace MindVault.Services
{
    public record AiMessage(string Role, string Content);

    public class AiService
    {
        private const string Model = "qwen3.5:4b";

        private const string Endpoint =
            "http://localhost:11434/api/chat";

        private static readonly HttpClient _client = new(
            new HttpClientHandler
            {
                UseProxy = false,
                AllowAutoRedirect = false
            })
        {
            Timeout = Timeout.InfiniteTimeSpan
        };


        // =====================================================
        // KOMUNIKACE S AI MODELEM
        // =====================================================

        public async Task<string> ChatAsync(
            IReadOnlyList<AiMessage> messages,
            Action<string> onChunk,
            CancellationToken cancellationToken)
        {
            using var timeout =
                CancellationTokenSource.CreateLinkedTokenSource(
                    cancellationToken);

            timeout.CancelAfter(TimeSpan.FromMinutes(3));

            CancellationToken token = timeout.Token;

            var requestBody = new
            {
                model = Model,

                messages = messages.Select(message => new
                {
                    role = message.Role,
                    content = message.Content
                }).ToArray(),

                stream = true,

                think = false,

                keep_alive = "10m",

                options = new
                {
                    temperature = 0.1,
                    num_ctx = 8192,
                    num_predict = 512
                }
            };

            try
            {
                using var request = new HttpRequestMessage(
                    HttpMethod.Post,
                    Endpoint)
                {
                    Content = JsonContent.Create(requestBody)
                };

                using var response = await _client.SendAsync(
                    request,
                    HttpCompletionOption.ResponseHeadersRead,
                    token);

                if (!response.IsSuccessStatusCode)
                {
                    string error = await response.Content
                        .ReadAsStringAsync(token);

                    throw new InvalidOperationException(
                        $"Chyba Ollamy ({(int)response.StatusCode}): {error}");
                }

                using var stream = await response.Content
                    .ReadAsStreamAsync(token);

                using var reader = new StreamReader(stream);

                var fullResponse = new StringBuilder();

                bool completed = false;


                // POSTUPNÉ ČTENÍ ODPOVĚDI

                while (true)
                {
                    token.ThrowIfCancellationRequested();

                    string? line = await reader.ReadLineAsync(token);

                    if (line == null)
                        break;

                    if (string.IsNullOrWhiteSpace(line))
                        continue;

                    using var json = JsonDocument.Parse(line);

                    JsonElement root = json.RootElement;


                    // KONTROLA CHYBY API

                    if (root.TryGetProperty("error", out var error))
                    {
                        throw new InvalidOperationException(
                            error.ToString());
                    }


                    // ZPRACOVÁNÍ ČÁSTI ODPOVĚDI

                    if (root.TryGetProperty("message", out var message)
                        && message.TryGetProperty("content", out var content))
                    {
                        string chunk = content.GetString() ?? "";

                        if (chunk.Length > 0)
                        {
                            fullResponse.Append(chunk);

                            onChunk(chunk);
                        }
                    }


                    // UKONČENÍ GENEROVÁNÍ

                    if (root.TryGetProperty("done", out var done)
                        && done.ValueKind == JsonValueKind.True)
                    {
                        completed = true;
                        break;
                    }
                }

                token.ThrowIfCancellationRequested();

                if (!completed)
                {
                    throw new IOException(
                        "Spojení s AI bylo neočekávaně ukončeno.");
                }

                return fullResponse.ToString();
            }
            catch (OperationCanceledException)
                when (!cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException(
                    "AI neodpověděla v časovém limitu 3 minut.");
            }
        }
    }
}