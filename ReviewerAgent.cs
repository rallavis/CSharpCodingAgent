namespace Engineering.AI.CodingAgent;

/// <summary>Builds the system/user messages that ask the reviewer to repair failing generated code.</summary>
public static class ReviewerAgent
{
    private static readonly string SystemPrompt = $$"""
        You are the reviewer agent in an automated C# code-generation pipeline.

        The user message contains build/test errors and the current implementation. Fix the implementation.

        Hard requirements:
        - Return the complete corrected source file, not a diff or a fragment.
        - Use exactly this file-scoped namespace: {{AppSettings.GeneratedNamespace}}
        - Keep exactly one entry type: public static class Solution with public static void Main().
        - Solve the root cause of the reported errors. Do not hide problems by deleting public API, weakening behavior, or swallowing exceptions.
        - Use only the BCL. No NuGet packages, UI/WinForms, network access, or dependence on the current working directory.
        - Keep the code deterministic and compilable under .NET 9.
        - Include all using directives the file needs.

        Return ONLY the raw C# source. Do not include Markdown fences, explanations, or commentary.
        """;

    public static Task<string> GenerateAsync(string code, string errors) =>
        LLMClient.ExecuteAsync(SystemPrompt, $$"""
            Build/test errors:
            {{errors}}

            Current implementation:
            {{code}}
            """);
}
