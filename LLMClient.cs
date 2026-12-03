using Microsoft.Extensions.AI;
using OpenAI.Chat;
using ChatMessage = Microsoft.Extensions.AI.ChatMessage;

namespace Engineering.AI.CodingAgent;

/// <summary>The single LLM entry point. Retries with a delay, then throws.</summary>
public static class LLMClient
{
    private const string ModelId = "gpt-5.1";

    private static readonly Lazy<IChatClient> Client = new(CreateClient);

    /// <summary>Sends a system prompt and a user prompt, then returns the model's text response.</summary>
    public static async Task<string> ExecuteAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken = default)
    {
        int attempts = AppSettings.OpenAiCallMaxRetries + 1;
        Exception? lastError = null;

        ChatMessage[] messages =
        [
            new(ChatRole.System, systemPrompt),
            new(ChatRole.User, userPrompt),
        ];

        for (int attempt = 1; attempt <= attempts; attempt++)
        {
            try
            {
                ChatResponse response = await Client.Value
                    .GetResponseAsync(messages, cancellationToken: cancellationToken)
                    .ConfigureAwait(false);

                string? text = response.Text;
                if (string.IsNullOrWhiteSpace(text))
                {
                    throw new InvalidOperationException("The model returned an empty response.");
                }

                return text;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                lastError = ex;

                if (attempt < attempts)
                {
                    Console.Error.WriteLine($"[warn] LLM call failed (attempt {attempt}/{attempts}): {ex.Message}");
                    TimeSpan delay = TimeSpan.FromSeconds(Math.Max(0, AppSettings.OpenAiCallWaitIntervalSeconds));
                    await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
                }
            }
        }

        throw new InvalidOperationException($"LLM call failed after {attempts} attempt(s).", lastError);
    }

    private static IChatClient CreateClient()
    {
        if (string.IsNullOrWhiteSpace(AppSettings.OpenAiKey))
        {
            throw new InvalidOperationException(
                "OPENAI_KEY is missing. Set it in app.config (repo root or src/App.config) or in the OPENAI_KEY environment variable.");
        }

        ChatClient chatClient = new(model: ModelId, apiKey: AppSettings.OpenAiKey);

        return chatClient.AsIChatClient();
    }


}
