namespace Engineering.AI.CodingAgent;

/// <summary>Exit code plus captured output of an external process.</summary>
public sealed class ProcessResult
{
    public ProcessResult(int exitCode, string standardOutput, string standardError)
    {
        ExitCode = exitCode;
        StandardOutput = standardOutput;
        StandardError = standardError;
    }

    public int ExitCode { get; }

    public string StandardOutput { get; }

    public string StandardError { get; }

    public bool Succeeded => ExitCode == 0;

    /// <summary>Stdout and stderr merged for reviewer/log output.</summary>
    public string CombinedOutput
    {
        get
        {
            bool hasStdout = !string.IsNullOrWhiteSpace(StandardOutput);
            bool hasStderr = !string.IsNullOrWhiteSpace(StandardError);

            if (hasStdout && hasStderr)
            {
                return StandardOutput.TrimEnd() + Environment.NewLine + StandardError;
            }

            return hasStdout ? StandardOutput : StandardError;
        }
    }

    public override string ToString() => $"Exit code {ExitCode}{Environment.NewLine}{CombinedOutput}";
}
