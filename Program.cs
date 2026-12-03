namespace Engineering.AI.CodingAgent;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        AppSettings.Load();

        if (args.Any(argument => string.Equals(argument, "--setup", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                Orchestrator.SetupProjects();
                Console.WriteLine($"Projects scaffolded in {AppSettings.GeneratedDirectory}");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[error] Setup failed: {ex.Message}");
                return 1;
            }
        }

        try
        {
            await Orchestrator.RunAsync();
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[error] {ex.Message}");
            return 1;
        }
    }
}
