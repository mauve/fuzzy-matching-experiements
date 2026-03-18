using System.Diagnostics;
using FuzzyMatcher;

/// <summary>
/// Standalone cold-start measurement. Compile and run as:
///   dotnet publish -c Release
///   dotnet publish -c Release -p:PublishAot=true
/// Then time: `time ./FuzzyMatcher.Benchmarks`
/// </summary>
public static class ColdStartBenchmark
{
    public static void Run()
    {
        var sw = Stopwatch.StartNew();

        // This triggers static init (loading commands, building entries)
        var count = CommandData.CommandCount;
        var initTime = sw.Elapsed;

        // First query — includes any remaining JIT for the matcher
        Span<MatchResult> results = stackalloc MatchResult[10];
        int matched = CommandMatcher.FindMatches("webpu grp gr", results, 10);
        var firstQueryTime = sw.Elapsed;

        // Warm query
        for (int i = 0; i < 100; i++)
            CommandMatcher.FindMatches("webpu grp gr", results, 10);
        var warmTime = sw.Elapsed;

        Console.WriteLine($"Commands loaded: {count}");
        Console.WriteLine($"Static init:     {initTime.TotalMicroseconds:F0} us");
        Console.WriteLine($"First query:     {(firstQueryTime - initTime).TotalMicroseconds:F0} us (includes JIT)");
        Console.WriteLine($"100x warm:       {(warmTime - firstQueryTime).TotalMicroseconds:F0} us ({(warmTime - firstQueryTime).TotalMicroseconds / 100:F0} us/query)");
        Console.WriteLine($"Total cold->result: {firstQueryTime.TotalMicroseconds:F0} us");
        Console.WriteLine($"Top result: {CommandData.GetCommandString(results[0].CommandIndex)} (score: {results[0].Score})");
    }
}
