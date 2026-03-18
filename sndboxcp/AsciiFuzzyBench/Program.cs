using AsciiFuzzyBench.Benchmarks;
using AsciiFuzzyBench.Fuzzy;
using BenchmarkDotNet.Running;

namespace AsciiFuzzyBench;

internal static class Program
{
    private static void Main(string[] args)
    {
        if (args.Length > 0 && string.Equals(args[0], "--smoke", StringComparison.Ordinal))
        {
            RunSmoke();
            return;
        }

        if (args.Length > 0 && string.Equals(args[0], "--cold-start", StringComparison.Ordinal))
        {
            RunColdStart(args);
            return;
        }

        BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }

    private static void RunSmoke()
    {
        var matcher = new StaticAsciiMatcher();
        Span<SearchResult> top = stackalloc SearchResult[5];
        var count = matcher.SearchTopK("webpu grp gr", top);

        Console.WriteLine($"Top matches ({count}):");
        for (var i = 0; i < count; i++)
        {
            var result = top[i];
            Console.WriteLine($"{i + 1}. {CommandCorpus.GetCommandString(result.CommandId)} (score={result.Score})");
        }
    }

    private static void RunColdStart(string[] args)
    {
        if (args.Length < 3)
        {
            throw new ArgumentException("Usage: --cold-start <optimized|baseline> <query>");
        }

        var mode = args[1];
        var query = string.Join(' ', args, 2, args.Length - 2);
        Span<SearchResult> top = stackalloc SearchResult[5];

        var count = mode switch
        {
            "optimized" => new StaticAsciiMatcher().SearchTopK(query, top),
            "baseline" => new BaselineAsciiMatcher().SearchTopK(query, top),
            _ => throw new ArgumentException("Matcher mode must be 'optimized' or 'baseline'.")
        };

        Console.WriteLine(count == 0 ? -1 : top[0].Score);
    }
}
