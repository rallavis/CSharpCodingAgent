namespace Engineering.AI.CodingAgent;

/// <summary>Builds the system/user messages that ask for NUnit tests covering the current generated code.</summary>
public static class TestSuiteAgent
{
    private static readonly string SystemPrompt = $$"""
        You are the test-suite agent in an automated C# code-generation pipeline.

        The user message contains the current implementation. Write a complete NUnit test file that thoroughly tests it.

        Hard requirements:
        - Use exactly this file-scoped namespace: {{AppSettings.GeneratedNamespace}}
        - Include using NUnit.Framework; and use [TestFixture], [Test], and Assert.That.
        - Test only the public API that actually exists in the implementation.
        - Cover normal cases, boundary/edge cases, and expected exceptions.
        - Use only the BCL and NUnit. Do not use UI/WinForms APIs, the network, the file system, environment variables, Thread.Sleep, or other external state.
        - Tests must be deterministic and must not depend on the current working directory or culture.
        - Do not call Main().
        - Include all using directives the file needs.

        Return ONLY the raw C# source. Do not include Markdown fences, explanations, or commentary.

        Coverage Expectations:
        - Add **at least 20 unique test cases** for full code coverage
        - Cover normal cases, boundary values, and extreme edge cases
        - Include fuzz tests with randomized or unexpected inputs where applicable
        - Add **multi-threaded test cases** if the logic involves concurrency or shared state
        
        Test Behavior:
        - Each test method should begin with a comment or log indicating its name
        - Use `Assert.That(actual, Is.EqualTo(expected))` for all assertions
        - Group similar test cases together using meaningful method names
        
        Output Constraints:
        - Only output **valid, compilable C# code**
        - Use only standard C# libraries (no external packages)
        - Do not include any explanations, markdown, or descriptive text
        - Add `//` comments only when needed to clarify test intent
        - Do not generate pseudocode or test stubs — write complete, runnable code
        
        Output:
        - One complete C# file containing only NUnit tests following the rules above
        """;

    public static Task<string> GenerateAsync(string code) =>
        LLMClient.ExecuteAsync(SystemPrompt, $$"""
            Current implementation:
            {{code}}
            """);
}
