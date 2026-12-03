using Microsoft.Extensions.Configuration;

namespace Engineering.AI.CodingAgent;

public enum AppType
{
    Console,
    WinForms,
    Web
}

/// <summary>
/// Loads harness settings from JSON configuration and environment variables.
/// Invalid values are clamped/fall back exactly as documented in CLAUDE.md.
/// </summary>
public static class AppSettings
{
    private const int DefaultOpenAiCallMaxRetries = 2;
    private const int DefaultOpenAiCallWaitIntervalSeconds = 2;
    private const int DefaultRunProcessMaxRetries = 2;
    private const int DefaultRunProcessTimeoutSeconds = 30;

    private const string GeneratedDirectoryName = "generated";
    private const string CodeFileName = "Solution.cs";
    private const string TestsFileName = "Tests.cs";
    private const string DesignDocumentMarkdownFileName = "DesignDocument.md";
    private const string DesignDocumentHtmlFileName = "DesignDocument.html";
    public const string GeneratedNamespace = "AgenticTest.Engineering.AI";
    public const string CodeProjectDirectoryName = "CSProject";
    public const string TestProjectDirectoryName = "TestProject";
    public const string SolutionFileName = "AIProjects.sln";

    public static string OpenAiKey { get; private set; } = string.Empty;

    public static int OpenAiCallMaxRetries { get; private set; } = DefaultOpenAiCallMaxRetries;

    public static int OpenAiCallWaitIntervalSeconds { get; private set; } = DefaultOpenAiCallWaitIntervalSeconds;

    public static int RunProcessMaxRetries { get; private set; } = DefaultRunProcessMaxRetries;

    public static int RunProcessTimeoutSeconds { get; private set; } = DefaultRunProcessTimeoutSeconds;

    public static AppType ApplicationType { get; private set; } = AppType.Console;

    public static readonly string SrcDirectory = Environment.CurrentDirectory;

    public static readonly string GeneratedDirectory = Path.Combine(SrcDirectory, GeneratedDirectoryName);
    public static readonly string CodeProjectDirectory = Path.Combine(GeneratedDirectory, CodeProjectDirectoryName);
    public static readonly string TestProjectDirectory = Path.Combine(GeneratedDirectory, TestProjectDirectoryName);
    public static readonly string SolutionFile = Path.Combine(GeneratedDirectory, SolutionFileName);
    public static readonly string CodeSourceFile = Path.Combine(CodeProjectDirectory, CodeFileName);
    public static readonly string TestSourceFile = Path.Combine(TestProjectDirectory, TestsFileName);
    public static readonly string TestProjectFile = TestSourceFile.Replace(TestsFileName, $"{TestProjectDirectoryName}.csproj");
    public static readonly string DesignDocumentMarkdownFile = Path.Combine(GeneratedDirectory, DesignDocumentMarkdownFileName);
    public static readonly string DesignDocumentHtmlFile = Path.Combine(GeneratedDirectory, DesignDocumentHtmlFileName);

   
    public static void Load()
    {
        string environmentName = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? "Production";
        IConfiguration configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .AddJsonFile($"appsettings.{environmentName}.json", optional: true, reloadOnChange: false)
            .AddEnvironmentVariables()
            .Build();

        OpenAiKey = configuration["OpenAI:ApiKey"]
            ?? configuration["OPENAI_KEY"]
            ?? string.Empty;
        OpenAiCallWaitIntervalSeconds = int.TryParse(configuration["OpenAI:WaitIntervalSeconds"], out int waitSeconds)
            && waitSeconds > 0 ? waitSeconds : DefaultOpenAiCallWaitIntervalSeconds;

        OpenAiCallMaxRetries = int.TryParse(configuration["OpenAI:MaxRetries"], out int maxRetries)
            && maxRetries > 0 ? maxRetries : DefaultOpenAiCallMaxRetries;

        RunProcessMaxRetries = int.TryParse(configuration["Process:MaxRetries"], out int runMaxRetries)
            && runMaxRetries > 0 ? runMaxRetries : DefaultRunProcessMaxRetries;

        RunProcessTimeoutSeconds = int.TryParse(configuration["Process:TimeoutSeconds"], out int runTimeoutSeconds)
            && runTimeoutSeconds > 0 ? runTimeoutSeconds : DefaultRunProcessTimeoutSeconds;

        ApplicationType = ParseAppType(configuration["Application:Type"]);
    }

    private static AppType ParseAppType(string? raw)
    {
        string? value = raw?.Trim();

        if (string.Equals(value, "winforms", StringComparison.OrdinalIgnoreCase))
        {
            return AppType.WinForms;
        }

        if (string.Equals(value, "web", StringComparison.OrdinalIgnoreCase))
        {
            return AppType.Web;
        }

        return AppType.Console;
    }
}
