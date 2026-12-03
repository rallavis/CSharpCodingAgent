using System.Configuration;
using System.Diagnostics;
using System.Text;

namespace Engineering.AI.CodingAgent;

/// <summary>
/// Process-execution layer. Retries only on timeout or exception, never on a non-zero exit code.
/// </summary>
public static class Utils
{
    public static ProcessResult Run(string commandLine, string? workingDirectory = null)
    {
        (string fileName, List<string> arguments) = SplitCommandLine(commandLine);
        int attempts = AppSettings.RunProcessMaxRetries + 1;
        ProcessResult? lastResult = null;

        for (int attempt = 1; attempt <= attempts; attempt++)
        {
            try
            {
                ExecutionOutcome outcome = ExecuteOnce(fileName, arguments, workingDirectory);
                lastResult = outcome.Result;

                if (!outcome.TimedOut)
                {
                    return outcome.Result;
                }
            }
            catch (Exception ex)
            {
                lastResult = new ProcessResult(-1, string.Empty, ex.Message);
            }

            if (attempt < attempts)
            {
                Console.Error.WriteLine($"[warn] Process failed; retrying ({attempt}/{AppSettings.RunProcessMaxRetries}): {fileName}");
            }
        }

        return lastResult ?? new ProcessResult(-1, string.Empty, "Process did not start.");
    }

    public static ProcessResult RunIn(string workingDirectory, string commandLine) => Run(commandLine, workingDirectory);

    private static ExecutionOutcome ExecuteOnce(string fileName, IReadOnlyList<string> arguments, string? workingDirectory)
    {
        ProcessStartInfo startInfo = new()
        {
            FileName = fileName,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };

        if (!string.IsNullOrWhiteSpace(workingDirectory))
        {
            startInfo.WorkingDirectory = workingDirectory;
        }

        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using Process process = new() { StartInfo = startInfo };
        process.Start();

        Task<string> standardOutput = process.StandardOutput.ReadToEndAsync();
        Task<string> standardError = process.StandardError.ReadToEndAsync();

        int timeoutMilliseconds = Math.Max(1, AppSettings.RunProcessTimeoutSeconds) * 1000;
        bool exited = process.WaitForExit(timeoutMilliseconds);

        if (!exited)
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch
            {
                // The process may have exited between the timeout and the kill.
            }

            try
            {
                process.WaitForExit(5000);
            }
            catch
            {
                // Nothing further can be done; return the timeout result below.
            }

            string timedOutStderr = WaitForOutput(standardError);
            string timeoutMessage = string.IsNullOrWhiteSpace(timedOutStderr)
                ? "Process timed out."
                : timedOutStderr.TrimEnd() + Environment.NewLine + "Process timed out.";

            return new ExecutionOutcome(
                new ProcessResult(-1, WaitForOutput(standardOutput), timeoutMessage),
                TimedOut: true);
        }

        // A second parameterless WaitForExit flushes the asynchronous output readers.
        process.WaitForExit();

        return new ExecutionOutcome(
            new ProcessResult(process.ExitCode, WaitForOutput(standardOutput), WaitForOutput(standardError)),
            TimedOut: false);
    }

    private static string WaitForOutput(Task<string> output)
    {
        try
        {
            return output.Wait(TimeSpan.FromSeconds(5)) ? output.Result : string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    /// <summary>Splits a command line into an executable and quote-aware arguments.</summary>
    internal static (string FileName, List<string> Arguments) SplitCommandLine(string commandLine)
    {
        if (string.IsNullOrWhiteSpace(commandLine))
        {
            throw new ArgumentException("Command line cannot be empty.", nameof(commandLine));
        }

        List<string> tokens = [];
        StringBuilder current = new();
        bool inQuotes = false;
        char quoteCharacter = '"';

        foreach (char character in commandLine)
        {
            if (inQuotes)
            {
                if (character == quoteCharacter)
                {
                    inQuotes = false;
                }
                else
                {
                    current.Append(character);
                }

                continue;
            }

            if (character is '"' or '\'')
            {
                inQuotes = true;
                quoteCharacter = character;
            }
            else if (char.IsWhiteSpace(character))
            {
                if (current.Length > 0)
                {
                    tokens.Add(current.ToString());
                    current.Clear();
                }
            }
            else
            {
                current.Append(character);
            }
        }

        if (inQuotes)
        {
            throw new FormatException($"Unterminated quote in command line: {commandLine}");
        }

        if (current.Length > 0)
        {
            tokens.Add(current.ToString());
        }

        if (tokens.Count == 0)
        {
            throw new ArgumentException("Command line cannot be empty.", nameof(commandLine));
        }

        return (tokens[0], tokens.Skip(1).ToList());
    }

    private sealed record ExecutionOutcome(ProcessResult Result, bool TimedOut);
}
