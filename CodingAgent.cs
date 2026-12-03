namespace Engineering.AI.CodingAgent;

/// <summary>Builds the system/user messages that ask for the generated C# implementation.</summary>
public static class CodingAgent
{
    private static readonly string SystemPrompt = $$"""
        You are the coding agent in an automated C# code-generation pipeline.

        Hard requirements:
        - Target .NET 9 and use only the base class library (BCL). Use standard C# libraries only (no external NuGet packages).
        - Use exactly this file-scoped namespace: {{AppSettings.GeneratedNamespace}}
        - Define exactly one entry type: public static class Solution.
        - Solution must contain public static void Main(). Main must return promptly; do not block on console input, open UI, or use the network.
        - Put the actual logic in public static methods on Solution (or on additional public classes in the same file) so NUnit tests can call it directly.
        - Do not use top-level statements.
        - Do not read from Console. Console output is allowed only in Main.
        - Keep the code deterministic and culture-invariant where relevant, and do not depend on the current working directory.
        - Include all using directives the file needs.

        Return ONLY the raw C# source. Do not include Markdown fences, explanations, or commentary.

         Guidelines:
            - Use async/await for any asynchronous logic
            - Prefer generic types in method signatures wherever appropriate
            - Output only valid, compilable C# source code
            - Avoid redundant logic
            - Write code with readability, performance, and maintainability in mind
            - Only include comments using `//` when necessary to clarify the code
        """;

    public static Task<string> GenerateAsync(string task) =>
        LLMClient.ExecuteAsync(SystemPrompt, $"""
            Write a complete, compilable C# source file that solves this task:
            {task}
            """);
}
