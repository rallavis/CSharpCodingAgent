using System.Net;
using System.Security.AccessControl;
using System.Xml.Linq;

namespace Engineering.AI.CodingAgent;

public static class Orchestrator
{
    public const int MaxRetries = 10;

    public static async Task RunAsync()
    {
        Console.WriteLine("Coding Agent - multi-agent C# code generation");
        Console.WriteLine("Enter a task, or 'exit' to quit.");

        while (true)
        {
            Console.Write("> ");
            string? input = Console.ReadLine();

            if (input is null)
            {
                break;
            }

            string task = input.Trim();

            if (task.Length == 0)
            {
                continue;
            }

            if (string.Equals(task, "exit", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            try
            {
                await ProcessTaskAsync(task);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[error] Task failed: {ex.Message}");
            }
        }

        Console.WriteLine("Goodbye.");
    }

    /// <summary>Wipes and re-scaffolds src/generated with the code project, test project, and solution.</summary>
    public static void SetupProjects()
    {
        Console.WriteLine($"Scaffolding generated projects in {AppSettings.GeneratedDirectory}...");

        if (Directory.Exists(AppSettings.GeneratedDirectory))
        {
            Directory.Delete(AppSettings.GeneratedDirectory, recursive: true);
        }

        Directory.CreateDirectory(AppSettings.GeneratedDirectory);

        string template = AppSettings.ApplicationType switch
        {
            AppType.WinForms => "winforms",
            AppType.Web => "web",
            _ => "console",
        };
        
        Console.WriteLine("Setup Project for App type: " + template);

        RunOrThrow(AppSettings.GeneratedDirectory, $"dotnet new {template} -o {AppSettings.CodeProjectDirectoryName} --framework net9.0");
        RunOrThrow(AppSettings.GeneratedDirectory, $"dotnet new nunit -o {AppSettings.TestProjectDirectoryName} --framework net9.0");
        RunOrThrow(AppSettings.GeneratedDirectory, $"dotnet new sln -n AIProjects --format sln");

        if (AppSettings.ApplicationType == AppType.WinForms)
        {
            RetargetTestProjectForWindows();
        }

        string codeProject = $"{AppSettings.CodeProjectDirectoryName}/{AppSettings.CodeProjectDirectoryName}.csproj";
        string testProject = $"{AppSettings.TestProjectDirectoryName}/{AppSettings.TestProjectDirectoryName}.csproj";

        RunOrThrow(AppSettings.GeneratedDirectory, $"dotnet sln {AppSettings.SolutionFileName} add {codeProject} {testProject}");
        RunOrThrow(AppSettings.GeneratedDirectory, $"dotnet add {testProject} reference {codeProject}");

        Console.WriteLine("Scaffolding complete.");
    }

    private static async Task ProcessTaskAsync(string task)
    {
        SetupProjects();

        Console.WriteLine("Generating implementation...");
        string code = StripCodeFence(await CodingAgent.GenerateAsync(task));
        WriteSource(AppSettings.CodeSourceFile, code);

        Console.WriteLine("Generating tests...");
        string tests = StripCodeFence(await TestSuiteAgent.GenerateAsync(code));
        WriteSource(AppSettings.TestSourceFile, tests);

        string testProjectRelativePath = Path.GetRelativePath(AppSettings.GeneratedDirectory, AppSettings.TestProjectFile)
            .Replace('\\', '/');
        string lastOutput = string.Empty;

        for (int attempt = 1; attempt <= MaxRetries; attempt++)
        {
            Console.WriteLine($"Attempt {attempt}/{MaxRetries}: building solution...");
            ProcessResult build = Utils.RunIn(
                AppSettings.GeneratedDirectory,
                $"dotnet build {AppSettings.SolutionFileName} --no-incremental");

            if (!build.Succeeded)
            {
                lastOutput = build.CombinedOutput;
                Console.WriteLine("Build failed; asking the reviewer to fix the implementation...");
                (code, tests) = await FixAsync(code, lastOutput);
                continue;
            }

            Console.WriteLine($"Attempt {attempt}/{MaxRetries}: running tests...");
            ProcessResult testsResult = Utils.RunIn(
                AppSettings.GeneratedDirectory,
                $"dotnet test {testProjectRelativePath} --no-build");

            if (!testsResult.Succeeded)
            {
                lastOutput = testsResult.CombinedOutput;
                Console.WriteLine("Tests failed; asking the reviewer to fix the implementation...");
                (code, tests) = await FixAsync(code, lastOutput);
                continue;
            }

            Console.WriteLine("Tests passed. Writing design document...");
            string designDocument = await DesignDocAgent.GenerateAsync(task, code);
            WriteDesignDocument(designDocument);

            Console.WriteLine($"Done. Design document: {AppSettings.DesignDocumentMarkdownFile}");
            return;
        }

        Console.WriteLine($"Retries exhausted after {MaxRetries} attempt(s). Last build/test output:");
        Console.WriteLine(lastOutput);
    }

    private static async Task<(string Code, string Tests)> FixAsync(string code, string errors)
    {
        string fixedCode = StripCodeFence(await ReviewerAgent.GenerateAsync(code, errors));
        WriteSource(AppSettings.CodeSourceFile, fixedCode);

        string newTests = StripCodeFence(await TestSuiteAgent.GenerateAsync(fixedCode));
        WriteSource(AppSettings.TestSourceFile, newTests);

        Console.WriteLine("Wrote reviewer's corrected implementation and regenerated tests.");
        return (fixedCode, newTests);
    }

    /// <summary>Removes one leading fence line and one trailing fence; otherwise returns the input unchanged.</summary>
    public static string StripCodeFence(string text)
    {
        string result = (text ?? string.Empty).Trim();

        if (result.StartsWith("```", StringComparison.Ordinal))
        {
            int firstNewline = result.IndexOf('\n');
            result = firstNewline >= 0 ? result[(firstNewline + 1)..] : string.Empty;
        }

        if (result.EndsWith("```", StringComparison.Ordinal))
        {
            int lastFence = result.LastIndexOf("```", StringComparison.Ordinal);
            result = result[..lastFence];
        }

        return result.Trim();
    }

    private static void RetargetTestProjectForWindows()
    {
        XDocument document = XDocument.Load(AppSettings.TestProjectFile);
        XNamespace xmlNamespace = document.Root!.Name.Namespace;

        XElement targetFramework = document.Descendants(xmlNamespace + "TargetFramework").First();
        targetFramework.Value = "net9.0-windows";

        XElement propertyGroup = targetFramework.Parent!;
        if (propertyGroup.Element(xmlNamespace + "UseWindowsForms") is null)
        {
            propertyGroup.Add(new XElement(xmlNamespace + "UseWindowsForms", "true"));
        }

        document.Save(AppSettings.TestProjectFile);
    }

    private static void WriteSource(string path, string contents)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, contents);
    }

    private static void WriteDesignDocument(string markdown)
    {
        WriteSource(AppSettings.DesignDocumentMarkdownFile, markdown);

        string html = $"""
            <!DOCTYPE html>
            <html>
            <head><meta charset="utf-8"><title>Design Document</title></head>
            <body>
            <pre>{WebUtility.HtmlEncode(markdown)}</pre>
            </body>
            </html>
            """ + Environment.NewLine;

        WriteSource(AppSettings.DesignDocumentHtmlFile, html);
    }

    private static void RunOrThrow(string workingDirectory, string commandLine)
    {
        ProcessResult result = Utils.RunIn(workingDirectory, commandLine);

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Command failed with exit code {result.ExitCode}: {commandLine}{Environment.NewLine}{result.CombinedOutput}");
        }
    }
}
