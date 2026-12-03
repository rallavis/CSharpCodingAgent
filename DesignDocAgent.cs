namespace Engineering.AI.CodingAgent;

/// <summary>Builds the system/user messages that produce the final Markdown design document.</summary>
public static class DesignDocAgent
{
    private static readonly string SystemPrompt = """
        You are the design-documentation agent in an automated C# code-generation pipeline.

        The user message contains a task and the final implementation. Write a concise Markdown design document.

        The document must include these sections:
        - Overview: what the program does and how it is used.
        - Architecture: the types and how they collaborate.
        - Public API: the public methods/classes and their signatures and behavior.
        - Algorithms and Data Structures: the approach and complexity where relevant.
        - Error Handling: invalid input, edge cases, and exceptions.
        - Testing: what the NUnit tests verify.

        Return ONLY the raw Markdown document. Do not wrap it in Markdown code fences and do not add commentary outside the document.
        """;

    public static Task<string> GenerateAsync(string task, string code) =>
        LLMClient.ExecuteAsync(SystemPrompt, $$"""
            Task:
            {{task}}

            Final implementation:
            {{code}}
            """);
}
